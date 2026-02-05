using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using MaskAL.Domain.TradingBot.Analysis;
using Microsoft.AspNetCore.SignalR;
using MaskAL.CloudPlatform.Infrastructure.Messaging;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAl_UI.Services;

public class CryptoAIService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CryptoAIService> _logger;
    private readonly MarketCache _marketCache;
    private readonly IHubContext<TradingHub> _hubContext;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (decimal Price, decimal Score)> _lastStates = new();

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
                    
                    // YENİ: Her coin tarandığında (Hızlı akış için)
                    scanner.OnCoinAnalyzed += async (symbol, isApproved, zScore, regSlope) =>
                    {
                        await _hubContext.Clients.All.SendAsync("ReceiveScanProgress", new {
                            symbol = symbol,
                            isApproved = isApproved,
                            zScore = zScore,
                            regSlope = regSlope,
                            time = DateTime.Now.ToString("HH:mm:ss.fff")
                        }, stoppingToken);
                    };

                    var results = await scanner.ScanMarketAsync(200);

                    if (results != null && results.Any())
                    {
                        _marketCache.UpdateAiCoins(results);

                        foreach (var opp in results)
                        {
                            // Delta Kontrolü: Gereksiz yayınları engelle
                            bool shouldBroadcast = true;
                            if (_lastStates.TryGetValue(opp.Symbol, out var last))
                            {
                                decimal priceDiff = Math.Abs(opp.CurrentPrice - last.Price) / (last.Price > 0 ? last.Price : 1);
                                decimal scoreDiff = Math.Abs(opp.Score - last.Score);
                                if (priceDiff < 0.0001m && scoreDiff < 1.0m) shouldBroadcast = false;
                            }

                            if (shouldBroadcast)
                            {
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
                                    rsi = opp.RSI,
                                    timestamp = DateTime.Now.ToString("HH:mm:ss.fff")
                                }, stoppingToken);

                                _lastStates[opp.Symbol] = (opp.CurrentPrice, opp.Score);

                                // YENİ: Yerel Dosya Loglama (Kullanıcı Talebi)
                                if (opp.Score >= 75)
                                {
                                    await LogSignalToFile(opp);
                                }
                            }
                        }
                    }

                    // SİSTEM LOGU: Tarama Bitti
                    await _hubContext.Clients.All.SendAsync("ReceiveScanProgress", new {
                        symbol = "SYSTEM",
                        isApproved = true,
                        time = DateTime.Now.ToString("HH:mm:ss"),
                        message = ">>> SCAN COMPLETED. [DELTA SYNC ACTIVE] <<<"
                    }, stoppingToken);

                    // 1 Dakika Bekle (Heartbeat ile)
                    for (int i = 0; i < 6; i++)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        await Task.Delay(10000, stoppingToken);
                        await _hubContext.Clients.All.SendAsync("ReceiveScanProgress", new {
                            symbol = "SYSTEM",
                            isApproved = true,
                            time = DateTime.Now.ToString("HH:mm:ss"),
                            message = "HEARTBEAT: Cluster Node Online"
                        }, stoppingToken);
                    }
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
