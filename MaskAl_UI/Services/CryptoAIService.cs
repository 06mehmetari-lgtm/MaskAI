using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using MaskAL.Domain.TradingBot;
using MaskAL.Domain.TradingBot.Analysis;
using MaskAL.Domain.TradingBot.Services;
using MaskAL.Domain.TradingBot.Models;
using Microsoft.AspNetCore.SignalR;
using MaskAL.CloudPlatform.Infrastructure.Messaging;

namespace MaskAl_UI.Services;

public class CryptoAIService : BackgroundService
{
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
        _logger.LogInformation("🚀 MaskAI [Quantum Cluster] Node Active.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // SİSTEM LOGU: Tarama Başladı
                await _hubContext.Clients.All.SendAsync("ReceiveScanProgress", new {
                    symbol = "SYSTEM",
                    isApproved = true,
                    time = DateTime.Now.ToString("HH:mm:ss"),
                    message = ">>> [QUANTUM CLUSTER] SCAN STARTED <<<"
                }, stoppingToken);

                using (var scope = _serviceProvider.CreateScope())
                {
                    var scanner = scope.ServiceProvider.GetRequiredService<MarketScanner>();
                    var orderExecutor = scope.ServiceProvider.GetRequiredService<OrderExecutor>();
                    var positionService = scope.ServiceProvider.GetRequiredService<PositionService>();

                    int bullishCount = _marketCache.GlobalBullishCount;
                    int bearishCount = _marketCache.GlobalBearishCount;
                    int currentScanned = 0;
                    int totalToScan = 0;

                    scanner.OnOpportunityFound += async (opp) =>
                    {
                        if (opp == null) return;
                        if (opp.Score >= 50) bullishCount++; else bearishCount++;

                        await _hubContext.Clients.All.SendAsync("ReceiveAIOpportunity", new {
                            symbol = opp.Symbol,
                            currentPrice = opp.CurrentPrice,
                            change24h = opp.Change24h,
                            volume24h = opp.Volume24h,
                            score = opp.Score,
                            rationale = opp.Rationale,
                            stopLoss = Math.Round(opp.StopLoss, 8),
                            takeProfit = Math.Round(opp.TakeProfit, 8),
                            breakEven = Math.Round(opp.BreakEvenStop, 8),
                            trailingStop = Math.Round(opp.TrailingStop, 8),
                            profitLadder = opp.ProfitLadder.Select(p => Math.Round(p, 8)).ToList(),
                            isFallback = opp.IsFallbackSignal,
                            isLowVol = opp.IsLowVolatilitySignal,
                            score4h = opp.Score4h,
                            shadowEntry = Math.Round(opp.ShadowEntryPrice, 8),
                            shadowPnL = Math.Round(opp.ShadowPnL, 2),
                            isShadowActive = opp.IsShadowTradeActive,
                            whaleTransfers = opp.WhaleTransfers,
                            sentiment = Math.Round(opp.SentimentScore, 2),
                            auditLog = opp.AuditLog,
                            zScore = opp.ZScore,
                            r2 = opp.R2,
                            ev = Math.Round(opp.ExpectedValue, 4),
                            kelly = Math.Round(opp.KellyFraction, 4),
                            quantity = Math.Round(opp.RecommendedQuantity, 4),
                            execType = opp.ExecutionType,
                            nATR = Math.Round(opp.nATR, 2),
                            divScore = Math.Round(opp.DivergenceScore, 2),
                            dw = opp.DurbinWatson,
                            institutionalRating = opp.InstitutionalRating,
                            detectedPatterns = opp.DetectedPatterns,
                            isAboveCloud = opp.IsAboveCloud,
                            pivot = Math.Round(opp.PivotPoint, 8),
                            s1 = Math.Round(opp.Support1, 8),
                            r1 = Math.Round(opp.Resistance1, 8),
                            passesFilters = opp.PassesFilters,
                            timestamp = DateTime.Now.ToString("HH:mm:ss.fff"),
                            bullishTotal = bullishCount,
                            bearishTotal = bearishCount,
                            progress = totalToScan > 0 ? $"({currentScanned}/{totalToScan})" : ""
                        }, stoppingToken);

                        if (opp.Score >= 75)
                        {
                            await LogSignalToFile(opp);
                        }

                        // Otomatik alım sadece AA ve AAA (rapor C.1); PassesFilters ve SL/TP > 0 zorunlu
                        if (TradingBotConstants.IsAutoBuyRating(opp.InstitutionalRating))
                        {
                            if (!opp.PassesFilters)
                            {
                                _logger.LogDebug("Auto-buy skipped: {Symbol} [{Rating}] PassesFilters=false.", opp.Symbol, opp.InstitutionalRating);
                                return;
                            }
                            if (opp.StopLoss <= 0 || opp.TakeProfit <= 0)
                            {
                                _logger.LogDebug("Auto-buy skipped: {Symbol} invalid SL/TP (SL={SL}, TP={TP}).", opp.Symbol, opp.StopLoss, opp.TakeProfit);
                                return;
                            }
                            try
                            {
                                var existingPosition = positionService.GetPositionBySymbol("demo_user", opp.Symbol);
                                if (existingPosition != null)
                                {
                                    _logger.LogDebug("Zaten açık pozisyon var: {Symbol}, tekrar alım yapılmadı.", opp.Symbol);
                                    return;
                                }
                                var firstOrder = await orderExecutor.ExecuteLadderedOrderAsync("demo_user", opp, "BOT_DISCOVERED");
                                if (firstOrder != null)
                                {
                                    await _hubContext.Clients.All.SendAsync("ReceiveBotBuy", new
                                    {
                                        symbol = opp.Symbol,
                                        institutionalRating = opp.InstitutionalRating,
                                        score = Math.Round((double)opp.Score, 1),
                                        quantity = Math.Round(opp.RecommendedQuantity * 0.4m, 4),
                                        entryPrice = firstOrder.ExecutedPrice,
                                        rationale = opp.Rationale,
                                        timestamp = DateTime.Now.ToString("HH:mm:ss")
                                    }, stoppingToken);
                                    _logger.LogInformation("BOT_DISCOVERED auto-buy executed: {Symbol} [{Rating}] Score {Score}", opp.Symbol, opp.InstitutionalRating, opp.Score);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Auto-buy failed for {Symbol} [{Rating}]", opp.Symbol, opp.InstitutionalRating);
                            }
                        }
                    };

                    scanner.OnCoinAnalyzed += async (symbol, isApproved, zScore, regSlope) =>
                    {
                        currentScanned++;
                        await _hubContext.Clients.All.SendAsync("ReceiveScanProgress", new {
                            symbol = symbol,
                            isApproved = isApproved,
                            zScore = zScore,
                            regSlope = regSlope,
                            time = DateTime.Now.ToString("HH:mm:ss.fff"),
                            scanned = currentScanned,
                            total = totalToScan
                        }, stoppingToken);
                    };

                    var results = await scanner.ScanMarketAsync(2000); 

                    if (results != null && results.Any())
                    {
                        _marketCache.UpdateAiCoins(results, bullishCount, bearishCount);
                    }

                    await _hubContext.Clients.All.SendAsync("ReceiveScanProgress", new {
                        symbol = "SYSTEM",
                        isApproved = true,
                        time = DateTime.Now.ToString("HH:mm:ss"),
                        message = ">>> SCAN COMPLETED. [CONTINUOUS MONITORING ACTIVE] <<<"
                    }, stoppingToken);

                    await Task.Delay(5000, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quantum Service Loop Error.");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task LogSignalToFile(CoinAnalysis opp)
    {
        try
        {
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string logDir = Path.Combine(desktopPath, "MaskAI_Logs");
            if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);

            string filePath = Path.Combine(logDir, "signals.txt");
            string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SIGNAL FOUND: {opp.Symbol} | Price: ${opp.CurrentPrice} | AI Score: {opp.Score:F0}% | Rationale: {opp.Rationale}\n";
            
            await File.AppendAllTextAsync(filePath, logEntry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write signal to local file.");
        }
    }
}
