using System.Diagnostics;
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
/// FAZ 7 (rapor B.3, C.7, §3.2, §4.2): GetPortfolio çağrılmadan da kademe dolumu ve SL/TP tetiklemesi periyodik çalışır.
/// Her BackgroundRiskIntervalSec saniyede: ProcessPendingLadderOrdersAsync → UpdateAllPositionPricesAsync → UpdatePositionsRiskAsync (callback ile satış).
/// Çakışan döngü çalıştırılmaz (tek seferde bir cycle); interval sabitlerle sınırlı (ClampBackgroundIntervalSec).
/// </summary>
public sealed class TradingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptions<TradingBotOptions> _options;
    private readonly ILogger<TradingBackgroundService> _logger;
    private readonly SemaphoreSlim _cycleLock = new(1, 1);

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

        _logger.LogInformation(
            "TradingBackgroundService started: userId={UserId}, interval={Interval}s, initialDelay={Delay}s",
            userId, intervalSec, initialDelaySec);

        if (initialDelaySec > 0)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(initialDelaySec), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSec));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunCycleAsync(userId, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("TradingBackgroundService stopping.");
        }
    }

    public override void Dispose()
    {
        _cycleLock.Dispose();
        base.Dispose();
    }

    /// <summary>
    /// Tek döngü: 1) Kademe limit dolumları 2) Fiyat güncelleme 3) SL/TP/trailing kontrolü ve tetiklenen pozisyonlar için satış.
    /// Çakışmayı önlemek için tek seferde bir cycle çalışır; önceki cycle bitmeden yeni tick atlanmaz (PeriodicTimer zaten bir sonraki tick'i bekler).
    /// </summary>
    private async Task RunCycleAsync(string userId, CancellationToken cancellationToken)
    {
        if (!await _cycleLock.WaitAsync(0, cancellationToken))
        {
            _logger.LogDebug("TradingBackgroundService: skipping tick (previous cycle still running).");
            return;
        }
        var sw = Stopwatch.StartNew();
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var orderExecutor = scope.ServiceProvider.GetRequiredService<OrderExecutor>();
            var positionService = scope.ServiceProvider.GetRequiredService<PositionService>();
            var walletService = scope.ServiceProvider.GetRequiredService<WalletService>();

            // 1. Bekleyen kademe limit emirlerini işle (tüm kullanıcıların emirleri; her emir kendi UserId'sine göre)
            await orderExecutor.ProcessPendingLadderOrdersAsync();

            // 2. Bu kullanıcının açık pozisyonlarının fiyatlarını güncelle
            await positionService.UpdateAllPositionPricesAsync(userId);

            // 3. SL/TP ve trailing kontrolü; tetiklenen pozisyonlar için satış (callback)
            await positionService.UpdatePositionsRiskAsync(userId, (pos, trigger) =>
            {
                _logger.LogInformation("Background: Position {Id} {Symbol} hit {Trigger}, closing.", pos.Id, pos.Symbol, trigger);
                try
                {
            orderExecutor.ExecuteMarketOrderAsync(userId, pos.Symbol, OrderSide.SELL, pos.Quantity, null, trigger)
                .GetAwaiter()
                .GetResult();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Background: Failed to close position {Id} on {Trigger}", pos.Id, trigger);
                }
            });

            // 4. Wallet total value güncelle (GetPortfolio ile aynı tutarlılık)
            var positionValue = positionService.GetTotalPositionValue(userId);
            walletService.UpdateTotalValue(userId, positionValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TradingBackgroundService cycle failed for user {UserId}", userId);
        }
        finally
        {
            _cycleLock.Release();
            sw.Stop();
            _logger.LogDebug("TradingBackgroundService cycle completed in {ElapsedMs}ms for {UserId}", sw.ElapsedMilliseconds, userId);
        }
    }
}
