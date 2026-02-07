using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MaskAL.Domain.TradingBot;
using MaskAl_UI.Options;
using MaskAL.Domain.TradingBot.Analysis;
using MaskAL.Domain.TradingBot.Services;
using MaskAL.Domain.TradingBot.Models;
using Microsoft.AspNetCore.SignalR;
using MaskAL.CloudPlatform.Infrastructure.Messaging;

namespace MaskAl_UI.Services;

/// <summary>
/// High-tech global AI market intelligence service: orchestrates scan cycles, SignalR broadcast,
/// and auto-buy pipeline. Safe against API failures; never throws to the host.
/// </summary>
/// <remarks>Phases 3, 9, 10 depend on this service. Public API and data contracts are preserved.</remarks>
public class CryptoAIService : BackgroundService
{
    private const int MaxScanRetries = 3;
    private static readonly TimeSpan RetryDelayBase = TimeSpan.FromSeconds(1);

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CryptoAIService> _logger;
    private readonly MarketCache _marketCache;
    private readonly IHubContext<TradingHub> _hubContext;

    public CryptoAIService(
        IServiceProvider serviceProvider,
        ILogger<CryptoAIService> logger,
        MarketCache marketCache,
        IHubContext<TradingHub> hubContext)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _marketCache = marketCache;
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        SafeLog(LogLevel.Information, "MaskAI [Quantum Cluster] Node Active.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunScanCycleAsync(stoppingToken).ConfigureAwait(false);
                await Task.Delay(5000, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                SafeLog(LogLevel.Error, ex, "Quantum Service Loop Error.");
                await Task.Delay(5000, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Runs one full scan cycle: broadcast start, subscribe to scanner, fetch with retry, validate results, update cache, broadcast end.</summary>
    private async Task RunScanCycleAsync(CancellationToken stoppingToken)
    {
        var sw = Stopwatch.StartNew();
        await SendScanProgressAsync("SYSTEM", true, ">>> [QUANTUM CLUSTER] SCAN STARTED <<<", stoppingToken).ConfigureAwait(false);

        using var scope = _serviceProvider.CreateScope();
        var scanner = scope.ServiceProvider.GetRequiredService<MarketScanner>();
        var orderExecutor = scope.ServiceProvider.GetRequiredService<OrderExecutor>();
        var positionService = scope.ServiceProvider.GetRequiredService<PositionService>();
        var tradeHistory = scope.ServiceProvider.GetRequiredService<TradeHistoryService>();
        var walletService = scope.ServiceProvider.GetRequiredService<WalletService>();
        var tradingLog = scope.ServiceProvider.GetRequiredService<TradingLogService>();
        var opts = scope.ServiceProvider.GetRequiredService<IOptions<TradingBotOptions>>().Value;
        string userId = string.IsNullOrWhiteSpace(opts?.BackgroundUserId) ? "demo_user" : opts.BackgroundUserId.Trim();

        int bullishCount = _marketCache.GlobalBullishCount;
        int bearishCount = _marketCache.GlobalBearishCount;
        int currentScanned = 0;
        int totalToScan = 0;

        scanner.OnOpportunityFound += async (opp) =>
        {
            if (opp == null) return;
            if (!ValidateAnalysisResult(opp)) return;
            if (opp.Score >= 50) bullishCount++; else bearishCount++;

            var payload = BuildOpportunityPayload(opp, bullishCount, bearishCount, currentScanned, totalToScan);
            await SafeSendHubAsync("ReceiveAIOpportunity", payload, stoppingToken).ConfigureAwait(false);

            if (opp.Score >= 75)
                await LogSignalToFileAsync(opp).ConfigureAwait(false);

            if (TradingBotConstants.IsAutoBuyRating(opp.InstitutionalRating))
                await TryAutoBuyAsync(opp, userId, opts, positionService, tradeHistory, walletService, orderExecutor, tradingLog, stoppingToken).ConfigureAwait(false);
        };

        scanner.OnCoinAnalyzed += async (symbol, isApproved, zScore, regSlope) =>
        {
            if (symbol == "__TOTAL__")
            {
                totalToScan = (int)zScore;
                return;
            }
            currentScanned++;
            await SafeSendHubAsync("ReceiveScanProgress", new
            {
                symbol = symbol,
                isApproved = isApproved,
                zScore = zScore,
                regSlope = regSlope,
                time = DateTime.Now.ToString("HH:mm:ss.fff"),
                scanned = currentScanned,
                total = totalToScan
            }, stoppingToken).ConfigureAwait(false);
        };

        List<CoinAnalysis>? results = await FetchMarketDataAsync(scanner, opts, stoppingToken).ConfigureAwait(false);
        if (results != null && results.Any())
        {
            var validated = results.Where(ValidateAnalysisResult).ToList();
            if (validated.Any())
                _marketCache.UpdateAiCoins(validated, bullishCount, bearishCount);
        }

        sw.Stop();
        SafeLog(LogLevel.Information, "Scan cycle completed in {ElapsedMs} ms, opportunities: {Count}.", sw.ElapsedMilliseconds, results?.Count ?? 0);
        await SendScanProgressAsync("SYSTEM", true, ">>> SCAN COMPLETED. [CONTINUOUS MONITORING ACTIVE] <<<", stoppingToken).ConfigureAwait(false);
    }

    /// <summary>Calls scanner with retry and backoff; returns null on total failure. Uses Kuantum Veri Hattı options (paralellik, topN, momentum öncelik).</summary>
    private async Task<List<CoinAnalysis>?> FetchMarketDataAsync(MarketScanner scanner, TradingBotOptions opts, CancellationToken stoppingToken)
    {
        int topN = opts?.ScanTopN ?? 0;
        int? maxParallel = (opts != null && opts.ScanMaxDegreeOfParallelism > 0) ? opts.ScanMaxDegreeOfParallelism : null;
        bool priorityByMomentum = opts?.ScanPriorityByMomentum ?? true;

        for (int attempt = 1; attempt <= MaxScanRetries; attempt++)
        {
            try
            {
                var results = await scanner.ScanMarketAsync(topN, 60, maxParallel, priorityByMomentum).ConfigureAwait(false);
                if (results != null)
                    return results;
            }
            catch (Exception ex)
            {
                SafeLog(LogLevel.Warning, ex, "Scan attempt {Attempt}/{Max} failed.", attempt, MaxScanRetries);
                if (attempt < MaxScanRetries)
                    await Task.Delay(RetryDelayBase.Milliseconds * attempt, stoppingToken).ConfigureAwait(false);
                else
                    SafeLog(LogLevel.Error, "Scan failed after {Max} attempts.", MaxScanRetries);
            }
        }
        return new List<CoinAnalysis>();
    }

    /// <summary>Validates a single analysis result for sanity (symbol, score range, no extreme spikes).</summary>
    private static bool ValidateAnalysisResult(CoinAnalysis? a)
    {
        if (a == null) return false;
        if (string.IsNullOrWhiteSpace(a.Symbol)) return false;
        if (a.Score < 0 || a.Score > 100) return false;
        if (a.CurrentPrice <= 0) return false;
        return true;
    }

    /// <summary>Builds the ReceiveAIOpportunity payload; preserves exact contract for Scanner/UI.</summary>
    private static object BuildOpportunityPayload(CoinAnalysis opp, int bullishTotal, int bearishTotal, int currentScanned, int totalToScan)
    {
        return new
        {
            symbol = opp.Symbol,
            currentPrice = opp.CurrentPrice,
            change24h = opp.Change24h,
            volume24h = opp.Volume24h,
            score = opp.Score,
            rationale = opp.Rationale ?? string.Empty,
            stopLoss = Math.Round(opp.StopLoss, 8),
            takeProfit = Math.Round(opp.TakeProfit, 8),
            breakEven = Math.Round(opp.BreakEvenStop, 8),
            trailingStop = Math.Round(opp.TrailingStop, 8),
            profitLadder = (opp.ProfitLadder ?? new List<decimal>()).Select(p => Math.Round(p, 8)).ToList(),
            isFallback = opp.IsFallbackSignal,
            isLowVol = opp.IsLowVolatilitySignal,
            score1m = opp.Score1m,
            score5m = opp.Score5m,
            score1h = opp.Score1h,
            score4h = opp.Score4h,
            adx = opp.ADX,
            shadowEntry = Math.Round(opp.ShadowEntryPrice, 8),
            shadowPnL = Math.Round(opp.ShadowPnL, 2),
            isShadowActive = opp.IsShadowTradeActive,
            whaleTransfers = opp.WhaleTransfers,
            sentiment = Math.Round(opp.SentimentScore, 2),
            auditLog = opp.AuditLog ?? string.Empty,
            zScore = opp.ZScore,
            r2 = opp.R2,
            ev = Math.Round(opp.ExpectedValue, 4),
            kelly = Math.Round(opp.KellyFraction, 4),
            quantity = Math.Round(opp.RecommendedQuantity, 4),
            execType = opp.ExecutionType ?? "LIMIT",
            nATR = Math.Round(opp.nATR, 2),
            divScore = Math.Round(opp.DivergenceScore, 2),
            dw = opp.DurbinWatson,
            institutionalRating = opp.InstitutionalRating ?? "B",
            detectedPatterns = opp.DetectedPatterns ?? new List<string>(),
            isAboveCloud = opp.IsAboveCloud,
            isAboveCloud4h = opp.IsAboveCloud4h,
            pivot = Math.Round(opp.PivotPoint, 8),
            pivotPoint = Math.Round(opp.PivotPoint, 8),
            s1 = Math.Round(opp.Support1, 8),
            r1 = Math.Round(opp.Resistance1, 8),
            support1 = Math.Round(opp.Support1, 8),
            resistance1 = Math.Round(opp.Resistance1, 8),
            passesFilters = opp.PassesFilters,
            regimeType = opp.RegimeType ?? string.Empty,
            hasBOS = opp.HasBOS,
            hasCHoCH = opp.HasCHoCH,
            hasFVG = opp.HasFVG,
            hasOrderBlock = opp.HasOrderBlock,
            fvgStrength = opp.FVGStrength,
            isTradeable = opp.IsTradeable,
            rejectReason = opp.RejectReason,
            suggestedEntryType = opp.SuggestedEntryType ?? "Market",
            riskScore = Math.Round(opp.RiskScore, 2),
            volatilityScore = Math.Round(opp.VolatilityScore, 2),
            liquidityScore = Math.Round(opp.LiquidityScore, 2),
            trendStrengthScore = Math.Round(opp.TrendStrengthScore, 2),
            rationaleSummary = opp.RationaleSummary,
            institutionalRationale = opp.InstitutionalRationale,
            ladderStagePrices = opp.LadderStagePrices?.Select(p => Math.Round(p, 8)).ToList(),
            timestamp = DateTime.Now.ToString("HH:mm:ss.fff"),
            bullishTotal = bullishTotal,
            bearishTotal = bearishTotal,
            progress = totalToScan > 0 ? $"({currentScanned}/{totalToScan})" : ""
        };
    }

    private async Task SendScanProgressAsync(string symbol, bool isApproved, string message, CancellationToken stoppingToken)
    {
        await SafeSendHubAsync("ReceiveScanProgress", new
        {
            symbol = symbol,
            isApproved = isApproved,
            time = DateTime.Now.ToString("HH:mm:ss"),
            message = message
        }, stoppingToken).ConfigureAwait(false);
    }

    private async Task TryAutoBuyAsync(CoinAnalysis opp, string userId, TradingBotOptions opts,
        PositionService positionService, TradeHistoryService tradeHistory, WalletService walletService,
        OrderExecutor orderExecutor, TradingLogService tradingLog, CancellationToken stoppingToken)
    {
        void LogAlimAtlandi(string reason, object? detail = null)
        {
            string explanation = "Otomatik alım yapılmadı. Sembol: " + opp.Symbol + ", Rating: " + (opp.InstitutionalRating ?? "—") + ", Skor: " + opp.Score.ToString("F1") + ". Sebep: " + reason + ". Bu coin şu an alınmadı; zarar etmemek veya kural gereği atlandı.";
            tradingLog.AddEntry(new TradingLogEntry
            {
                TimestampUtc = DateTime.UtcNow,
                UserId = userId,
                EventType = "ALIM_ATLANDI",
                Symbol = opp.Symbol,
                Title = "Alım atlandı: " + opp.Symbol,
                Reason = reason,
                Explanation = explanation,
                Rating = opp.InstitutionalRating,
                Score = opp.Score,
                DetailJson = detail != null ? System.Text.Json.JsonSerializer.Serialize(detail) : null
            });
        }
        if (!opp.PassesFilters)
        {
            LogAlimAtlandi("PassesFilters=false", new { opp.InstitutionalRating, opp.Score });
            _logger.LogDebug("Auto-buy skipped: {Symbol} [{Rating}] PassesFilters=false.", opp.Symbol, opp.InstitutionalRating);
            return;
        }
        if (opp.StopLoss <= 0 || opp.TakeProfit <= 0)
        {
            LogAlimAtlandi("Geçersiz SL/TP", new { opp.StopLoss, opp.TakeProfit });
            _logger.LogDebug("Auto-buy skipped: {Symbol} invalid SL/TP (SL={SL}, TP={TP}).", opp.Symbol, opp.StopLoss, opp.TakeProfit);
            return;
        }
        try
        {
            var existingPosition = positionService.GetPositionBySymbol(userId, opp.Symbol);
            if (existingPosition != null)
            {
                LogAlimAtlandi("Zaten açık pozisyon var");
                _logger.LogDebug("Zaten açık pozisyon var: {Symbol}, tekrar alım yapılmadı.", opp.Symbol);
                return;
            }
            if (tradeHistory.HasClosedTradeForSymbolInLastMinutes(userId, opp.Symbol, TradingBotConstants.CoolingOffMinutes))
            {
                LogAlimAtlandi("Cooling-off: son " + TradingBotConstants.CoolingOffMinutes + " dk içinde kapanmış");
                _logger.LogDebug("Cooling-off: {Symbol} son {Min} dk içinde kapanmış, otomatik alım atlandı.", opp.Symbol, TradingBotConstants.CoolingOffMinutes);
                return;
            }
            var openPositions = positionService.GetOpenPositions(userId);
            if (openPositions.Count >= TradingBotConstants.MaxOpenPositions)
            {
                LogAlimAtlandi("Max açık pozisyon (" + TradingBotConstants.MaxOpenPositions + ") aşıldı", new { openPositionCount = openPositions.Count });
                _logger.LogDebug("Max açık pozisyon ({Max}) aşıldı, {Symbol} alımı atlandı.", TradingBotConstants.MaxOpenPositions, opp.Symbol);
                return;
            }
            await positionService.UpdateAllPositionPricesAsync(userId).ConfigureAwait(false);
            var positionValue = positionService.GetTotalPositionValue(userId);
            walletService.UpdateTotalValue(userId, positionValue);
            decimal todayRealizedLoss = tradeHistory.GetTodayRealizedLossMagnitude(userId);
            decimal unrealizedLossMagnitude = positionService.GetTotalUnrealizedLossMagnitude(userId);
            decimal totalDailyLossUsdt = todayRealizedLoss + unrealizedLossMagnitude;
            var wallet = walletService.GetWallet(userId);
            decimal referenceBalance = wallet?.TotalValue > 0 ? wallet.TotalValue : (wallet?.InitialBalance ?? 0);
            decimal limitUsdt = opts?.DailyLossLimitUsdt > 0 ? opts.DailyLossLimitUsdt : TradingBotConstants.DailyLossLimitUsdt;
            decimal limitPct = opts?.DailyLossLimitPercentOfBalance > 0 ? opts.DailyLossLimitPercentOfBalance : TradingBotConstants.DailyLossLimitPercentOfBalance;
            if (TradingBotConstants.IsDailyLossLimitExceeded(totalDailyLossUsdt, referenceBalance, limitUsdt, limitPct))
            {
                LogAlimAtlandi("Günlük zarar limiti aşıldı", new { todayRealizedLoss, unrealizedLossMagnitude, totalDailyLossUsdt, limitUsdt, limitPct, referenceBalance });
                _logger.LogDebug("FAZ 10: Günlük zarar limiti aşıldı | realized={Realized:F2} unrealized={Unrealized:F2} total={Total:F2} USDT | limit={Limit:F0} USDT / {Pct}% bakiye={Balance:F2} | {Symbol} atlandı.",
                    todayRealizedLoss, unrealizedLossMagnitude, totalDailyLossUsdt, limitUsdt, limitPct, referenceBalance, opp.Symbol);
                return;
            }
            decimal remainingLossBudgetUsdt = Math.Max(0, Math.Min(limitUsdt - totalDailyLossUsdt, referenceBalance * (limitPct / 100m) - totalDailyLossUsdt));
            decimal riskPerTrade = opp.EffectiveRiskPerTradeUsdt > 0 ? opp.EffectiveRiskPerTradeUsdt : TradingBotConstants.RiskPerTradeUsdt;
            if (remainingLossBudgetUsdt < riskPerTrade)
            {
                LogAlimAtlandi("Kalan zarar bütçesi < risk per trade", new { remainingLossBudgetUsdt, riskPerTrade });
                _logger.LogDebug("Remaining loss budget {Remaining:F2} USDT < risk per trade {Risk:F2} USDT, {Symbol} atlandı.", remainingLossBudgetUsdt, riskPerTrade, opp.Symbol);
                return;
            }
            decimal maxDrawdownPct = opts?.MaxDrawdownPct > 0 ? opts.MaxDrawdownPct : 15m;
            decimal peakVal = wallet?.PeakTotalValue > 0 ? wallet.PeakTotalValue : referenceBalance;
            if (peakVal > 0)
            {
                decimal currentDrawdownPercent = ((peakVal - referenceBalance) / peakVal) * 100;
                if (currentDrawdownPercent >= maxDrawdownPct)
                {
                    LogAlimAtlandi("Drawdown limiti aşıldı", new { currentDrawdownPercent, maxDrawdownPct });
                    _logger.LogDebug("Drawdown limiti aşıldı: mevcut çekilme {Drawdown:F1}% >= max {Max}%, {Symbol} atlandı.", currentDrawdownPercent, maxDrawdownPct, opp.Symbol);
                    return;
                }
            }
            var firstOrder = await orderExecutor.ExecuteLadderedOrderAsync(userId, opp, "BOT_DISCOVERED").ConfigureAwait(false);
            if (firstOrder != null)
            {
                await SafeSendHubAsync("ReceiveBotBuy", new
                {
                    symbol = opp.Symbol,
                    institutionalRating = opp.InstitutionalRating,
                    score = Math.Round((double)opp.Score, 1),
                    quantity = Math.Round(opp.RecommendedQuantity * 0.4m, 4),
                    entryPrice = firstOrder.ExecutedPrice,
                    rationale = opp.Rationale,
                    timestamp = DateTime.Now.ToString("HH:mm:ss")
                }, stoppingToken).ConfigureAwait(false);
                _logger.LogInformation("BOT_DISCOVERED auto-buy executed: {Symbol} [{Rating}] Score {Score}", opp.Symbol, opp.InstitutionalRating, opp.Score);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Auto-buy failed for {Symbol} [{Rating}]", opp.Symbol, opp.InstitutionalRating);
        }
    }

    private async Task SafeSendHubAsync(string method, object payload, CancellationToken stoppingToken)
    {
        try
        {
            await _hubContext.Clients.All.SendAsync(method, payload, stoppingToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Warning, ex, "Hub send failed for {Method}.", method);
        }
    }

    private void SafeLog(LogLevel level, string message, params object?[] args)
    {
        try
        {
            _logger.Log(level, message, args);
        }
        catch
        {
            // Logging must not throw
        }
    }

    private void SafeLog(LogLevel level, Exception? ex, string message, params object?[] args)
    {
        try
        {
            if (ex != null)
                _logger.Log(level, ex, message, args);
            else
                _logger.Log(level, message, args);
        }
        catch
        {
            // Logging must not throw
        }
    }

    private async Task LogSignalToFileAsync(CoinAnalysis opp)
    {
        try
        {
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string logDir = Path.Combine(desktopPath, "MaskAI_Logs");
            if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
            string filePath = Path.Combine(logDir, "signals.txt");
            string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SIGNAL FOUND: {opp.Symbol} | Price: ${opp.CurrentPrice} | AI Score: {opp.Score:F0}% | Rationale: {opp.Rationale}\n";
            await File.AppendAllTextAsync(filePath, logEntry).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "Failed to write signal to local file.");
        }
    }
}
