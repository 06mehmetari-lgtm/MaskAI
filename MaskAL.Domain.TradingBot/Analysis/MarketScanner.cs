using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Analysis;

/// <summary>
/// Tüm marketi tarar ve en iyi coinleri bulur
/// </summary>
public class MarketScanner
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly CoinAnalyzer _analyzer;
    private readonly ILogger<MarketScanner> _logger;

    public MarketScanner(
        IBinanceRestClient binanceClient,
        CoinAnalyzer analyzer,
        ILogger<MarketScanner> logger)
    {
        _binanceClient = binanceClient;
        _analyzer = analyzer;
        _logger = logger;
    }

    /// <summary>
    /// Tüm USDT paritelerini tarar
    /// </summary>
    /// <param name="topN">Kaç coin analiz edilsin? (hacim sıralamalı)</param>
    /// <param name="minScore">Minimum skor (0-100)</param>
    /// <returns>En iyi coinler (skor sıralamalı)</returns>
    public async Task<List<CoinAnalysis>> ScanMarketAsync(int topN = 200, decimal minScore = 60)
    {
        _logger.LogInformation("Market scan başlatılıyor: Top {TopN} coin, Min Score: {MinScore}", topN, minScore);

        try
        {
            // 1. Tüm USDT paritelerini al ve hacme göre sırala
            var allTickers = await _binanceClient.Get24hTickerAsync();
            var usdtPairs = allTickers
                .Where(t => t.Symbol.EndsWith("USDT") && !t.Symbol.Contains("UP") && !t.Symbol.Contains("DOWN")) // Leveraged token'ları ele
                .OrderByDescending(t => t.QuoteVolume)
                .Take(topN)
                .ToList();

            _logger.LogInformation("{Count} USDT pariteleri bulundu", usdtPairs.Count);

            // 2. Paralel analiz (rate limit'e dikkat - max 5 paralel)
            var results = new ConcurrentBag<CoinAnalysis>();
            var semaphore = new SemaphoreSlim(5); // Max 5 eşzamanlı istek

            var tasks = usdtPairs.Select(async ticker =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var analysis = await _analyzer.AnalyzeAsync(ticker.Symbol);
                    
                    if (analysis != null && analysis.PassesFilters && analysis.Score >= minScore)
                    {
                        results.Add(analysis);
                        _logger.LogInformation("✅ {Symbol}: Score {Score}, Trend: {Trend}", 
                            analysis.Symbol, analysis.Score, analysis.TrendDirection);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Analiz hatası: {Symbol}", ticker.Symbol);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);

            // 3. Sırala ve döndür
            var sortedResults = results
                .OrderByDescending(r => r.Score)
                .ThenByDescending(r => r.Volume24h)
                .Take(10)
                .ToList();

            _logger.LogInformation("Tarama tamamlandı: {Count} coin filtreleri geçti", sortedResults.Count);

            return sortedResults;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Market scan hatası");
            return new List<CoinAnalysis>();
        }
    }
}
