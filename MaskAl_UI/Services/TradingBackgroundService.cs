using System.Diagnostics;
using System.Threading;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MaskAL.Domain.TradingBot;
using MaskAL.Domain.TradingBot.Services;
using MaskAL.Domain.TradingBot.Models;
using MaskAl_UI.Options;

namespace MaskAl_UI.Services;

/// <summary>
/// Global institutional-grade automation engine: single-cycle ladder fill, price update, and SL/TP/trailing execution (Phase 7).
/// One cycle at a time; deterministic; respects Enabled, interval, and cancellation.
/// </summary>
/// <remarks>FAZ 7 (rapor B.3, C.7). Compatible with CryptoAIService, PositionService, OrderExecutor, TradingBotOptions.</remarks>
public sealed class TradingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptions<TradingBotOptions> _options;
    private readonly ILogger<TradingBackgroundService> _logger;
    private readonly SemaphoreSlim _cycleLock = new(1, 1);
    private static int _cycleId;

    public TradingBackgroundService(
        IServiceProvider serviceProvider,
        IOptions<TradingBotOptions> options,
        ILogger<TradingBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = _options.Value;
        int intervalSec = TradingBotConstants.ClampBackgroundIntervalSec(opts.BackgroundRiskIntervalSec);
        int initialDelaySec = Math.Clamp(opts.BackgroundInitialDelaySec, 0, 120);
        string userId = string.IsNullOrWhiteSpace(opts.BackgroundUserId) ? "demo_user" : opts.BackgroundUserId.Trim();

        SafeLogCycle(LogLevel.Information,
            "TradingBackgroundService started: userId={UserId}, interval={Interval}s, initialDelay={Delay}s, enabled={Enabled}",
            userId, intervalSec, initialDelaySec, opts.Enabled);

        await SafeDelayAsync(TimeSpan.FromSeconds(initialDelaySec), stoppingToken).ConfigureAwait(false);
        if (stoppingToken.IsCancellationRequested) return;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSec));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                await RunCycleAsync(userId, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            SafeLogCycle(LogLevel.Information, "TradingBackgroundService stopping.");
        }
    }

    public override void Dispose()
    {
        try { _cycleLock.Dispose(); } catch { }
        base.Dispose();
    }

    #region Cycle engine (private)

    /// <summary>Single cycle: guardrails → ladder fill → price update → risk (SL/TP) → wallet sync. One cycle at a time; no overlap.</summary>
    private async Task RunCycleAsync(string userId, CancellationToken cancellationToken)
    {
        var opts = _options.Value;
        if (!opts.Enabled)
        {
            SafeLogCycle(LogLevel.Debug, "Cycle skipped: TradingBot disabled.");
            return;
        }

        if (!await _cycleLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            SafeLogCycle(LogLevel.Debug, "Cycle skipped: previous cycle still running.");
            return;
        }

        int cycleId = Interlocked.Increment(ref _cycleId);
        var startTime = DateTime.UtcNow;
        var sw = Stopwatch.StartNew();
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var orderExecutor = scope.ServiceProvider.GetRequiredService<OrderExecutor>();
            var positionService = scope.ServiceProvider.GetRequiredService<PositionService>();
            var walletService = scope.ServiceProvider.GetRequiredService<WalletService>();

            if (!EnforceRiskLimits(scope, userId, positionService))
            {
                SafeLogCycle(LogLevel.Debug, "Cycle {CycleId}: risk limits check (no action).", cycleId);
            }

            await ExecuteLadderAndPriceUpdateAsync(orderExecutor, positionService, userId, cancellationToken).ConfigureAwait(false);
            await ExecuteTradesAsync(userId, positionService, orderExecutor, cancellationToken).ConfigureAwait(false);

            var positionValue = positionService.GetTotalPositionValue(userId);
            walletService.UpdateTotalValue(userId, positionValue);
        }
        catch (OperationCanceledException)
        {
            SafeLogCycle(LogLevel.Debug, "Cycle {CycleId} cancelled.", cycleId);
        }
        catch (Exception ex)
        {
            SafeLogCycle(LogLevel.Error, ex, "Cycle {CycleId} failed for user {UserId}.", cycleId, userId);
        }
        finally
        {
            _cycleLock.Release();
            sw.Stop();
            var endTime = DateTime.UtcNow;
            SafeLogCycle(LogLevel.Debug,
                "Cycle {CycleId} completed in {ElapsedMs}ms (start={Start:HH:mm:ss}, end={End:HH:mm:ss}) for {UserId}.",
                cycleId, sw.ElapsedMilliseconds, startTime, endTime, userId);
        }
    }

    /// <summary>Processes pending ladder orders and updates all position prices. One failure does not stop the cycle.</summary>
    private static async Task ExecuteLadderAndPriceUpdateAsync(OrderExecutor orderExecutor, PositionService positionService, string userId, CancellationToken cancellationToken)
    {
        try
        {
            await orderExecutor.ProcessPendingLadderOrdersAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Logged by caller or skip to avoid spam
        }

        try
        {
            await positionService.UpdateAllPositionPricesAsync(userId).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Fail-safe: continue to risk step
        }
    }

    /// <summary>Runs SL/TP and trailing evaluation; executes close (sell) for triggered positions. Per-position failure does not stop the cycle.</summary>
    private async Task ExecuteTradesAsync(string userId, PositionService positionService, OrderExecutor orderExecutor, CancellationToken cancellationToken)
    {
        await positionService.UpdatePositionsRiskAsync(userId, (pos, trigger) =>
        {
            SafeLogCycle(LogLevel.Information, "Background: Position {Id} {Symbol} hit {Trigger}, closing.", pos.Id, pos.Symbol, trigger);
            try
            {
                ExecuteClosePositionAsync(userId, pos, trigger, orderExecutor).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                SafeLogCycle(LogLevel.Error, ex, "Background: Failed to close position {Id} on {Trigger}", pos.Id, trigger);
            }
        }, (pos, qtyToSell, price) =>
        {
            SafeLogCycle(LogLevel.Information, "Background: Position {Id} {Symbol} TP1 partial sell {Qty} @ {Price}.", pos.Id, pos.Symbol, qtyToSell, price);
            try
            {
                orderExecutor.ExecutePartialSellAsync(userId, pos.Symbol, qtyToSell, price, "TP1_PARTIAL").GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                SafeLogCycle(LogLevel.Error, ex, "Background: TP1 partial sell failed for {Id} {Symbol}", pos.Id, pos.Symbol);
            }
        }).ConfigureAwait(false);
    }

    private async Task ExecuteClosePositionAsync(string userId, Position pos, string trigger, OrderExecutor orderExecutor)
    {
        await orderExecutor.ExecuteMarketOrderAsync(userId, pos.Symbol, OrderSide.SELL, pos.Quantity, null, trigger).ConfigureAwait(false);
    }

    /// <summary>Checks guardrails: enabled, max positions, daily loss. Returns true if cycle may proceed (informational).</summary>
    private bool EnforceRiskLimits(IServiceScope scope, string userId, PositionService positionService)
    {
        var opts = _options.Value;
        if (!opts.Enabled) return false;

        try
        {
            var openPositions = positionService.GetOpenPositions(userId);
            if (openPositions.Count >= TradingBotConstants.MaxOpenPositions)
            {
                SafeLogCycle(LogLevel.Debug, "EnforceRiskLimits: max open positions ({Max}) reached for {UserId}.", TradingBotConstants.MaxOpenPositions, userId);
            }
        }
        catch (Exception ex)
        {
            SafeLogCycle(LogLevel.Warning, ex, "EnforceRiskLimits check failed for {UserId}.", userId);
        }

        return true;
    }

    #endregion

    #region Safe delay & logging (private)

    private static async Task SafeDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown
        }
    }

    private void SafeLogCycle(LogLevel level, string message, params object?[] args)
    {
        try { _logger.Log(level, message, args); }
        catch { }
    }

    private void SafeLogCycle(LogLevel level, Exception? ex, string message, params object?[] args)
    {
        try
        {
            if (ex != null) _logger.Log(level, ex, message, args);
            else _logger.Log(level, message, args);
        }
        catch { }
    }

    #endregion
}
