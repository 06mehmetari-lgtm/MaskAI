using Microsoft.AspNetCore.Mvc;
using MaskAL.Domain.Market.Infrastructure.MarketDataProviders;
using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;

namespace MaskAl_UI.Controllers;

public class MarketController : Controller
{
    private readonly IMarketDataProvider _marketDataProvider;
    private readonly ILogger<MarketController> _logger;

    public MarketController(IMarketDataProvider marketDataProvider, ILogger<MarketController> logger)
    {
        _marketDataProvider = marketDataProvider;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var symbols = new[] { "BTCUSDT", "ETHUSDT", "BNBUSDT", "SOLUSDT", "XRPUSDT" };
        var prices = new List<AssetPrice>();
        var ctSource = new CancellationTokenSource(TimeSpan.FromSeconds(2)); // 2 saniye veri topla

        try
        {
            await foreach (var price in _marketDataProvider.GetLivePriceStreamAsync(symbols, ctSource.Token))
            {
                prices.Add(price);
                // Her sembol için en az bir fiyat aldığımızda döngüyü kırabiliriz ama şimdilik süre dolana kadar toplayalım
                // Demoda hızlı yanıt için son fiyatları alıp göstermek makul olabilir.
            }
        }
        catch (OperationCanceledException)
        {
            // Süre doldu, elimizdeki verileri gösterelim.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Market verileri alınırken hata oluştu.");
            ViewBag.Error = "Market verilerine şu anda ulaşılamıyor.";
        }

        // Sembole göre gruplayıp en son fiyatı alalım
        var distinctPrices = prices
            .GroupBy(p => p.Symbol)
            .Select(g => g.Last())
            .OrderBy(p => p.Symbol)
            .ToList();

        return View(distinctPrices);
    }
}
