using Microsoft.AspNetCore.Mvc;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAl_UI.Controllers;

/// <summary>
/// Coin verisi servisi: Binance üzerinden ticker, mum, order book, işlem geçmişi ve
/// parametre ile tek sembol için tüm veriyi (Full) döndürür.
/// </summary>
public class CoinDataController : Controller
{
    private readonly IBinanceRestClient _binance;
    private readonly ILogger<CoinDataController> _logger;
    private static List<string>? _cachedSymbols;
    private static DateTime _symbolsCacheTime = DateTime.MinValue;
    private const int SymbolsCacheMinutes = 2;

    public CoinDataController(IBinanceRestClient binance, ILogger<CoinDataController> logger)
    {
        _binance = binance;
        _logger = logger;
    }

    /// <summary>Servis sayfası (View).</summary>
    public IActionResult Index() => View();

    #region API Endpoints (parametre ile çağrılabilir)

    /// <summary>24 saatlik ticker — tek sembol.</summary>
    /// <param name="symbol">Sembol (örn: BTCUSDT)</param>
    [HttpGet]
    [Route("CoinData/Api/Ticker")]
    public async Task<IActionResult> ApiTicker([FromQuery] string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest(Json(new { success = false, error = "symbol gerekli." }));
        try
        {
            var ticker = await _binance.Get24hTickerAsync(symbol.Trim().ToUpper()).ConfigureAwait(false);
            return Json(new { success = true, data = MapTicker(ticker) });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ticker failed: {Symbol}", symbol);
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Tüm sembollerin 24 saatlik ticker listesi (isteğe bağlı: quote ile filtre).</summary>
    /// <param name="quote">Örn: USDT — sadece bu quote ile bitenler</param>
    [HttpGet]
    [Route("CoinData/Api/TickerAll")]
    public async Task<IActionResult> ApiTickerAll([FromQuery] string? quote = null)
    {
        try
        {
            var list = await _binance.Get24hTickerAsync().ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(quote))
            {
                var q = quote.Trim().ToUpper();
                list = list.Where(t => t.Symbol.EndsWith(q)).ToList();
            }
            return Json(new { success = true, count = list.Count, data = list.Select(MapTicker).ToList() });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "TickerAll failed");
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Anlık fiyat.</summary>
    [HttpGet]
    [Route("CoinData/Api/Price")]
    public async Task<IActionResult> ApiPrice([FromQuery] string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest(Json(new { success = false, error = "symbol gerekli." }));
        try
        {
            var price = await _binance.GetPriceAsync(symbol.Trim().ToUpper()).ConfigureAwait(false);
            return Json(new { success = true, symbol = symbol.Trim().ToUpper(), price });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Price failed: {Symbol}", symbol);
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Mum verileri (OHLCV) — grafik davranışı için.</summary>
    /// <param name="symbol">Sembol</param>
    /// <param name="interval">1m, 3m, 5m, 15m, 30m, 1h, 2h, 4h, 6h, 8h, 12h, 1d, 3d, 1w, 1M</param>
    /// <param name="limit">Mum sayısı (varsayılan 100, max 1000)</param>
    [HttpGet]
    [Route("CoinData/Api/Klines")]
    public async Task<IActionResult> ApiKlines(
        [FromQuery] string symbol,
        [FromQuery] string interval = "1h",
        [FromQuery] int limit = 100)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest(Json(new { success = false, error = "symbol gerekli." }));
        limit = Math.Clamp(limit, 1, 1000);
        try
        {
            var klines = await _binance.GetKlinesAsync(symbol.Trim().ToUpper(), interval, limit).ConfigureAwait(false);
            var data = klines.Select(k => new
            {
                k.Symbol,
                k.Interval,
                openTime = k.OpenTime,
                openTimeUtc = DateTimeOffset.FromUnixTimeMilliseconds(k.OpenTime).UtcDateTime,
                k.Open,
                k.High,
                k.Low,
                k.Close,
                k.Volume,
                closeTime = k.CloseTime,
                quoteVolume = k.QuoteAssetVolume,
                numberOfTrades = k.NumberOfTrades,
                takerBuyBaseVolume = k.TakerBuyBaseAssetVolume,
                takerBuyQuoteVolume = k.TakerBuyQuoteAssetVolume
            }).ToList();
            return Json(new { success = true, count = data.Count, data });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Klines failed: {Symbol}", symbol);
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Emir defteri (derinlik).</summary>
    /// <param name="symbol">Sembol</param>
    /// <param name="limit">5, 10, 20, 50, 100, 500, 1000</param>
    [HttpGet]
    [Route("CoinData/Api/OrderBook")]
    public async Task<IActionResult> ApiOrderBook([FromQuery] string symbol, [FromQuery] int limit = 50)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest(Json(new { success = false, error = "symbol gerekli." }));
        int[] allowed = { 5, 10, 20, 50, 100, 500, 1000 };
        if (!allowed.Contains(limit)) limit = 50;
        try
        {
            var ob = await _binance.GetOrderBookAsync(symbol.Trim().ToUpper(), limit).ConfigureAwait(false);
            return Json(new
            {
                success = true,
                data = new
                {
                    ob.Symbol,
                    ob.LastUpdateId,
                    ob.Timestamp,
                    imbalance = ob.Imbalance,
                    bids = ob.Bids.Select(b => new { b.Price, b.Quantity }).ToList(),
                    asks = ob.Asks.Select(a => new { a.Price, a.Quantity }).ToList()
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OrderBook failed: {Symbol}", symbol);
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Son işlemler (trades).</summary>
    /// <param name="symbol">Sembol</param>
    /// <param name="limit">1–1000</param>
    [HttpGet]
    [Route("CoinData/Api/Trades")]
    public async Task<IActionResult> ApiTrades([FromQuery] string symbol, [FromQuery] int limit = 100)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest(Json(new { success = false, error = "symbol gerekli." }));
        limit = Math.Clamp(limit, 1, 1000);
        try
        {
            var trades = await _binance.GetRecentTradesAsync(symbol.Trim().ToUpper(), limit).ConfigureAwait(false);
            var data = trades.Select(t => new
            {
                t.Symbol,
                t.Id,
                t.Price,
                t.Quantity,
                t.Time,
                timeUtc = DateTimeOffset.FromUnixTimeMilliseconds(t.Time).UtcDateTime,
                t.Side,
                t.IsBuyerMaker,
                t.IsBestMatch
            }).ToList();
            return Json(new { success = true, count = data.Count, data });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Trades failed: {Symbol}", symbol);
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Tek istekte ticker, fiyat, mum, order book ve son işlemler (Full).</summary>
    [HttpGet]
    [Route("CoinData/Api/Full")]
    public async Task<IActionResult> ApiFull(
        [FromQuery] string symbol,
        [FromQuery] string interval = "1h",
        [FromQuery] int klineLimit = 100,
        [FromQuery] int depthLimit = 50,
        [FromQuery] int tradeLimit = 100)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return BadRequest(Json(new { success = false, error = "symbol gerekli." }));
        var sym = symbol.Trim().ToUpper();
        klineLimit = Math.Clamp(klineLimit, 1, 1000);
        tradeLimit = Math.Clamp(tradeLimit, 1, 1000);
        int[] allowedDepth = { 5, 10, 20, 50, 100, 500, 1000 };
        if (!allowedDepth.Contains(depthLimit)) depthLimit = 50;

        try
        {
            var tickerTask = _binance.Get24hTickerAsync(sym);
            var priceTask = _binance.GetPriceAsync(sym);
            var klinesTask = _binance.GetKlinesAsync(sym, interval, klineLimit);
            var orderBookTask = _binance.GetOrderBookAsync(sym, depthLimit);
            var tradesTask = _binance.GetRecentTradesAsync(sym, tradeLimit);

            await Task.WhenAll(tickerTask, priceTask, klinesTask, orderBookTask, tradesTask).ConfigureAwait(false);

            var ticker = await tickerTask;
            var price = await priceTask;
            var klines = await klinesTask;
            var orderBook = await orderBookTask;
            var trades = await tradesTask;

            return Json(new
            {
                success = true,
                symbol = sym,
                interval,
                timestamp = DateTime.UtcNow,
                ticker = MapTicker(ticker),
                price,
                klines = klines.Select(k => new
                {
                    k.OpenTime,
                    openTimeUtc = DateTimeOffset.FromUnixTimeMilliseconds(k.OpenTime).UtcDateTime,
                    k.Open,
                    k.High,
                    k.Low,
                    k.Close,
                    k.Volume,
                    k.NumberOfTrades
                }).ToList(),
                orderBook = new
                {
                    orderBook.LastUpdateId,
                    orderBook.Timestamp,
                    imbalance = orderBook.Imbalance,
                    bids = orderBook.Bids.Select(b => new { b.Price, b.Quantity }).ToList(),
                    asks = orderBook.Asks.Select(a => new { a.Price, a.Quantity }).ToList()
                },
                trades = trades.Select(t => new
                {
                    t.Id,
                    t.Price,
                    t.Quantity,
                    t.Time,
                    timeUtc = DateTimeOffset.FromUnixTimeMilliseconds(t.Time).UtcDateTime,
                    t.Side
                }).ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Full failed: {Symbol}", symbol);
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    /// <summary>Sembol listesi (USDT ile bitenler; önbellek 2 dk).</summary>
    [HttpGet]
    [Route("CoinData/Api/Symbols")]
    public async Task<IActionResult> ApiSymbols([FromQuery] string? quote = "USDT")
    {
        try
        {
            if (_cachedSymbols != null && (DateTime.UtcNow - _symbolsCacheTime).TotalMinutes < SymbolsCacheMinutes)
            {
                var filtered = string.IsNullOrWhiteSpace(quote)
                    ? _cachedSymbols
                    : _cachedSymbols.Where(s => s.EndsWith(quote.Trim().ToUpper())).ToList();
                return Json(new { success = true, count = filtered.Count, data = filtered });
            }
            var tickers = await _binance.Get24hTickerAsync().ConfigureAwait(false);
            _cachedSymbols = tickers.Select(t => t.Symbol).Distinct().OrderBy(s => s).ToList();
            _symbolsCacheTime = DateTime.UtcNow;
            var list = string.IsNullOrWhiteSpace(quote)
                ? _cachedSymbols
                : _cachedSymbols.Where(s => s.EndsWith(quote.Trim().ToUpper())).ToList();
            return Json(new { success = true, count = list.Count, data = list });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Symbols failed");
            return StatusCode(500, Json(new { success = false, error = ex.Message }));
        }
    }

    #endregion

    private static object MapTicker(Ticker t)
    {
        return new
        {
            t.Symbol,
            lastPrice = t.LastPrice,
            priceChange = t.PriceChange,
            priceChangePercent = t.PriceChangePercent,
            highPrice = t.HighPrice,
            lowPrice = t.LowPrice,
            volume = t.Volume,
            quoteVolume = t.QuoteVolume,
            t.OpenTime,
            t.CloseTime,
            t.Count,
            t.LastUpdateTime
        };
    }
}
