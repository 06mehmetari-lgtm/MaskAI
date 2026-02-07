using System.Collections.Concurrent;
using System.Threading.Tasks.Dataflow;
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
    /// Yeni bir fırsat bulunduğunda tetiklenir
    /// </summary>
    public event Func<CoinAnalysis, Task>? OnOpportunityFound;

    /// <summary>
    /// Herhangi bir coin analiz edildiğinde (onaylı veya red) tetiklenir
    /// </summary>
    public event Func<string, bool, decimal, decimal, Task>? OnCoinAnalyzed;


    /// <summary>
    /// Tüm USDT paritelerini tarar. topN &lt;= 0 ise çekilen tüm coinler taranır; topN &gt; 0 ise hacme göre ilk topN coin.
    /// priorityByMomentum: true ise hacimden sonra fiyat değişimine göre sıralanır (hareketli coinler önce).
    /// </summary>
    public async Task<List<CoinAnalysis>> ScanMarketAsync(int topN = 0, decimal minScore = 60, int? maxDegreeOfParallelism = null, bool priorityByMomentum = true)
    {
        int parallelism = maxDegreeOfParallelism ?? 45;
        if (parallelism < 1) parallelism = 45;
        _logger.LogInformation("🚀 [Quantum-Speed] Market scan başlatılıyor (paralellik={Parallelism}, momentum öncelik={Momentum}).", parallelism, priorityByMomentum);

        try
        {
            var allTickers = await _binanceClient.Get24hTickerAsync();
            var quotes = new[] { "USDT", "FDUSD", "USDC", "TUSD", "BNB", "BTC", "ETH", "TRY", "EUR" };
            var query = allTickers
                .Where(t => quotes.Any(q => t.Symbol.EndsWith(q)) && 
                           !t.Symbol.Contains("UP") && 
                           !t.Symbol.Contains("DOWN") && 
                           !t.Symbol.Contains("BULL") && 
                           !t.Symbol.Contains("BEAR"))
                .OrderByDescending(t => t.QuoteVolume);
            if (priorityByMomentum)
                query = query.ThenByDescending(t => Math.Abs(t.PriceChangePercent));
            var ordered = query.ToList();
            var usdtPairs = topN > 0 ? ordered.Take(topN).ToList() : ordered;
            _logger.LogInformation("Taranacak coin sayısı: {Count} (topN={TopN})", usdtPairs.Count, topN);

            if (!usdtPairs.Any()) return new List<CoinAnalysis>();

            // Broadcast total count for progress tracking
            if (OnCoinAnalyzed != null) 
                await OnCoinAnalyzed.Invoke("__TOTAL__", true, (decimal)usdtPairs.Count, 0);

            var results = new ConcurrentBag<CoinAnalysis>();

            // --- TPL DATAFLOW PIPELINE: gecikme yok, yapılandırılabilir paralellik ---
            var analysisBlock = new TransformBlock<Ticker, CoinAnalysis?>(async ticker => 
            {
                try {
                    if (OnCoinAnalyzed != null) await OnCoinAnalyzed.Invoke(ticker.Symbol, false, 0, 0);

                    var analysis = await _analyzer.AnalyzeAsync(ticker.Symbol);
                    
                    if (analysis != null && OnCoinAnalyzed != null)
                        await OnCoinAnalyzed.Invoke(ticker.Symbol, analysis.PassesFilters, analysis.ZScore, analysis.RegressionSlope);

                    return analysis;
                }
                catch (Exception ex) {
                    _logger.LogWarning("Pipeline Hatası {Symbol}: {Message}", ticker.Symbol, ex.Message);
                    return null;
                }
            }, new ExecutionDataflowBlockOptions { 
                MaxDegreeOfParallelism = parallelism,
                EnsureOrdered = false 
            });

            var resultBlock = new ActionBlock<CoinAnalysis?>(async analysis => 
            {
                if (analysis != null)
                {
                    results.Add(analysis);
                    
                    // YENİ: Filtre beklemeden anlık yayını her durum için tetikle
                    if (OnOpportunityFound != null)
                    {
                        await OnOpportunityFound.Invoke(analysis);
                    }
                }
            });

            analysisBlock.LinkTo(resultBlock, new DataflowLinkOptions { PropagateCompletion = true });

            // Pipeline besle
            foreach (var ticker in usdtPairs) { analysisBlock.Post(ticker); }

            analysisBlock.Complete();
            await resultBlock.Completion;

            // 3. Sırala ve Filtrele (Phase 13: Smart Decision)
            var allAnalyzed = results
                .OrderByDescending(r => r.Score)
                .ThenByDescending(r => r.Volume24h)
                .ToList();

            List<CoinAnalysis> finalResults;

            // KADEME 1: Elite Filter (Score >= 80)
            finalResults = allAnalyzed.Where(r => r.Score >= 80 && r.R2 >= 0.60m).ToList();

            // KADEME 2: Dynamic Adaptation (Eğer elit coin yoksa threshold düşür)
            if (!finalResults.Any())
            {
                _logger.LogInformation(">>> [DYNAMIC ADAPTATION] 80+ Skor bulunamadı. Threshold 75'e çekiliyor.");
                finalResults = allAnalyzed.Where(r => r.Score >= 75 && r.R2 >= 0.50m).ToList();
            }

            // KADEME 3: Fallback "Best Fit" Mode (Eğer hala boşsa en iyileri getir)
            if (!finalResults.Any())
            {
                _logger.LogInformation(">>> [FALLBACK MODE] Market sessiz. Best Fit listesi hazırlanıyor.");
                finalResults = allAnalyzed.Take(10).ToList();
                foreach (var r in finalResults) 
                {
                    r.IsFallbackSignal = true;
                    r.PassesFilters = true; // Gösterilmesi için
                }
            }
            else
            {
                // Tüm bulunanları döndür
                finalResults = finalResults.ToList();
            }

            _logger.LogInformation("Tarama bitti: {Found} sonuç üretildi. (Fallback: {IsFallback})", 
                finalResults.Count, finalResults.Any(r => r.IsFallbackSignal));
            
            return finalResults;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Quantum Scan Hatası.");
            return new List<CoinAnalysis>();
        }
    }

    /// <summary>
    /// Sadece verilen sembolleri tarar (Portfolio: açık pozisyon + bekleyen emirler).
    /// OnCoinAnalyzed / OnOpportunityFound tetiklenir; dönen liste ham analiz sonuçlarıdır.
    /// </summary>
    public async Task<List<CoinAnalysis>> ScanSymbolsAsync(IReadOnlyList<string> symbols, int? maxDegreeOfParallelism = null)
    {
        if (symbols == null || symbols.Count == 0)
        {
            _logger.LogInformation("[Portfolio Scan] Sembol listesi boş.");
            return new List<CoinAnalysis>();
        }

        int parallelism = maxDegreeOfParallelism ?? 28;
        if (parallelism < 1) parallelism = 28;

        var symbolSet = symbols.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).Distinct().ToHashSet();
        if (symbolSet.Count == 0) return new List<CoinAnalysis>();

        _logger.LogInformation("[Portfolio Scan] {Count} sembol taranıyor (paralellik={Parallelism}): {Symbols}", symbolSet.Count, parallelism, string.Join(", ", symbolSet.Take(10)) + (symbolSet.Count > 10 ? "..." : ""));

        try
        {
            var allTickers = await _binanceClient.Get24hTickerAsync();
            var tickers = allTickers.Where(t => symbolSet.Contains(t.Symbol)).ToList();
            if (tickers.Count == 0)
            {
                _logger.LogWarning("[Portfolio Scan] Ticker listesinde eşleşen sembol bulunamadı.");
                return new List<CoinAnalysis>();
            }

            if (OnCoinAnalyzed != null)
                await OnCoinAnalyzed.Invoke("__TOTAL__", true, (decimal)tickers.Count, 0);

            var results = new ConcurrentBag<CoinAnalysis>();
            var analysisBlock = new TransformBlock<Ticker, CoinAnalysis?>(async ticker =>
            {
                try
                {
                    if (OnCoinAnalyzed != null) await OnCoinAnalyzed.Invoke(ticker.Symbol, false, 0, 0);
                    var analysis = await _analyzer.AnalyzeAsync(ticker.Symbol);
                    if (analysis != null && OnCoinAnalyzed != null)
                        await OnCoinAnalyzed.Invoke(ticker.Symbol, analysis.PassesFilters, analysis.ZScore, analysis.RegressionSlope);
                    return analysis;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[Portfolio Scan] {Symbol} analiz hatası.", ticker.Symbol);
                    return null;
                }
            }, new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = parallelism, EnsureOrdered = false });

            var resultBlock = new ActionBlock<CoinAnalysis?>(async analysis =>
            {
                if (analysis != null)
                {
                    results.Add(analysis);
                    if (OnOpportunityFound != null)
                        await OnOpportunityFound.Invoke(analysis);
                }
            });

            analysisBlock.LinkTo(resultBlock, new DataflowLinkOptions { PropagateCompletion = true });
            foreach (var t in tickers) analysisBlock.Post(t);
            analysisBlock.Complete();
            await resultBlock.Completion;

            var list = results.OrderByDescending(r => r.Score).ToList();
            _logger.LogInformation("[Portfolio Scan] Bitti: {Count} analiz.", list.Count);
            return list;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Portfolio Scan] Hata.");
            return new List<CoinAnalysis>();
        }
    }
}
