using Microsoft.AspNetCore.Mvc;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Analysis;
using MaskAL.Domain.TradingBot.Services;
using MaskAL.Domain.TradingBot.Models;
using MaskAl_UI.Services;

namespace MaskAl_UI.Controllers;

public class TradingBotController : Controller
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly MarketScanner _marketScanner;
    private readonly WalletService _walletService;
    private readonly PositionService _positionService;
    private readonly OrderExecutor _orderExecutor;
    private readonly TradeHistoryService _tradeHistory;
    private readonly MarketCache _marketCache;

    public TradingBotController(
        IBinanceRestClient binanceClient,
        MarketScanner marketScanner,
        WalletService walletService,
        PositionService positionService,
        OrderExecutor orderExecutor,
        TradeHistoryService tradeHistory,
        MarketCache marketCache)
    {
        _binanceClient = binanceClient;
        _marketScanner = marketScanner;
        _walletService = walletService;
        _positionService = positionService;
        _orderExecutor = orderExecutor;
        _tradeHistory = tradeHistory;
        _marketCache = marketCache;
    }

    /// <summary>
    /// Test sayfası - Gerçek Binance verilerini göster
    /// </summary>
    public IActionResult Test()
    {
        return View();
    }

    /// <summary>
    /// Scanner sayfası - En iyi coinleri bul
    /// </summary>
    public IActionResult Scanner()
    {
        return View();
    }

    /// <summary>
    /// Portfolio sayfası - Paper trading
    /// </summary>
    public IActionResult Portfolio()
    {
        return View();
    }

    /// <summary>
    /// API: Gerçek zamanlı fiyat bilgisi (AJAX için)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetLiveData(string symbol = "BTCUSDT")
    {
        try
        {
            var ticker = await _binanceClient.Get24hTickerAsync(symbol);
            return Json(new
            {
                success = true,
                symbol = ticker.Symbol,
                price = ticker.LastPrice,
                change = ticker.PriceChangePercent,
                high = ticker.HighPrice,
                low = ticker.LowPrice,
                volume = ticker.QuoteVolume,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    public IActionResult LivePrices() => View();

    /// <summary>
    /// API: Tüm coinlerin listesi
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAllTickers()
    {
        try
        {
            var tickers = await _binanceClient.Get24hTickerAsync();
            var usdtPairs = tickers
                .Where(t => t.Symbol.EndsWith("USDT") && !t.Symbol.Contains("UP") && !t.Symbol.Contains("DOWN"))
                .OrderByDescending(t => t.QuoteVolume)
                .Take(100)
                .Select(t => new
                {
                    symbol = t.Symbol,
                    price = t.LastPrice,
                    change = t.PriceChangePercent,
                    volume = t.QuoteVolume,
                    high = t.HighPrice,
                    low = t.LowPrice
                });

            return Json(new { success = true, data = usdtPairs });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// API: Market tarama - Bellekteki hazır AI sonuçlarını döndürür (Anlık)
    /// </summary>
    [HttpPost]
    public IActionResult ScanMarket([FromBody] ScanRequest request)
    {
        try
        {
            var results = _marketCache.GetTopAiCoins();
            
            return Json(new
            {
                success = true,
                scannedCount = 200,
                foundCount = results.Count,
                results = results.Select(r => new
                {
                    symbol = r.Symbol,
                    currentPrice = r.CurrentPrice,
                    change24h = r.Change24h,
                    volume24h = r.Volume24h,
                    score = r.Score,
                    rationale = r.Rationale,
                    institutionalRating = r.InstitutionalRating,
                    detectedPatterns = r.DetectedPatterns,
                    isAboveCloud = r.IsAboveCloud,
                    pivot = r.PivotPoint,
                    s1 = r.Support1,
                    r1 = r.Resistance1,
                    zScore = r.ZScore,
                    r2 = r.R2,
                    ev = r.ExpectedValue,
                    kelly = r.KellyFraction,
                    quantity = r.RecommendedQuantity,
                    execType = r.ExecutionType,
                    nATR = r.nATR,
                    divScore = r.DivergenceScore,
                    score1m = r.Score1m,
                    score5m = r.Score5m,
                    score1h = r.Score1h,
                    timestamp = DateTime.Now.ToString("HH:mm:ss")
                }),
                scanTime = _marketCache.LastAiScanTime.ToString("HH:mm:ss")
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// API: Cüzdan oluştur
    /// </summary>
    [HttpPost]
    public IActionResult CreateWallet([FromBody] CreateWalletRequest request)
    {
        try
        {
            var userId = request.UserId ?? "demo_user";
            var wallet = _walletService.GetWallet(userId);
            
            if (wallet == null)
            {
                wallet = _walletService.CreateWallet(userId, request.InitialBalance ?? 10000m);
            }

            return Json(new { success = true, wallet });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// API: İşlem yap (al/sat)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ExecuteTrade([FromBody] TradeRequest request)
    {
        try
        {
            var userId = request.UserId ?? "demo_user";
            
            var order = await _orderExecutor.ExecuteMarketOrderAsync(
                userId,
                request.Symbol!,
                request.Side,
                request.Quantity
            );

            return Json(new
            {
                success = order.Status == OrderStatus.FILLED,
                order = new
                {
                    id = order.Id,
                    symbol = order.Symbol,
                    side = order.Side.ToString(),
                    quantity = order.Quantity,
                    executedPrice = order.ExecutedPrice,
                    commission = order.Commission,
                    slippage = order.Slippage,
                    status = order.Status.ToString()
                },
                error = order.ErrorMessage
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// API: Portfolio bilgilerini al
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPortfolio(string userId = "demo_user")
    {
        try
        {
            var wallet = _walletService.GetWallet(userId);
            if (wallet == null)
            {
                wallet = _walletService.CreateWallet(userId);
            }

            // Pozisyon fiyatlarını güncelle
            await _positionService.UpdateAllPositionPricesAsync(userId);

            var positions = _positionService.GetOpenPositions(userId);
            var recentTrades = _tradeHistory.GetRecentTrades(userId, 20);
            var stats = _tradeHistory.GetStats(userId);

            // Wallet total value güncelle
            var positionValue = _positionService.GetTotalPositionValue(userId);
            _walletService.UpdateTotalValue(userId, positionValue);

            return Json(new
            {
                success = true,
                wallet = new
                {
                    initialBalance = wallet.InitialBalance,
                    currentBalance = wallet.CurrentBalance,
                    lockedBalance = wallet.LockedBalance,
                    totalValue = wallet.TotalValue,
                    totalPnL = wallet.TotalPnL,
                    totalPnLPercent = wallet.TotalPnLPercent
                },
                positions = positions.Select(p => new
                {
                    id = p.Id,
                    symbol = p.Symbol,
                    quantity = p.Quantity,
                    entryPrice = p.EntryPrice,
                    currentPrice = p.CurrentPrice,
                    unrealizedPnL = p.UnrealizedPnL,
                    unrealizedPnLPercent = p.UnrealizedPnLPercent,
                    investedAmount = p.InvestedAmount,
                    currentValue = p.CurrentValue,
                    duration = p.Duration.ToString(@"hh\:mm\:ss")
                }),
                recentTrades = recentTrades.Select(t => new
                {
                    symbol = t.Symbol,
                    side = t.Side.ToString(),
                    quantity = t.Quantity,
                    entryPrice = t.EntryPrice,
                    exitPrice = t.ExitPrice,
                    realizedPnL = t.RealizedPnL,
                    realizedPnLPercent = t.RealizedPnLPercent,
                    closedAt = t.ClosedAt,
                    duration = t.Duration.ToString(@"hh\:mm\:ss")
                }),
                stats = new
                {
                    totalTrades = stats.TotalTrades,
                    winningTrades = stats.WinningTrades,
                    losingTrades = stats.LosingTrades,
                    winRate = stats.WinRate,
                    totalPnL = stats.TotalPnL,
                    averagePnL = stats.AveragePnL,
                    bestTrade = stats.BestTrade,
                    worstTrade = stats.WorstTrade,
                    totalCommission = stats.TotalCommission
                }
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    public class ScanRequest
    {
        public int? TopN { get; set; }
        public decimal? MinScore { get; set; }
    }

    public class CreateWalletRequest
    {
        public string? UserId { get; set; }
        public decimal? InitialBalance { get; set; }
    }

    public class TradeRequest
    {
        public string? UserId { get; set; }
        public string? Symbol { get; set; }
        public OrderSide Side { get; set; }
        public decimal Quantity { get; set; }
    }
}

