using System.Net;
using System.Text.Json;
using System.Globalization;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

public class BinanceRestClient : Interfaces.IBinanceRestClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BinanceRestClient> _logger;
    private readonly SemaphoreSlim _rateLimiter;
    private const string BaseUrl = "https://api.binance.com/api/v3";
    private const string FailoverUrl = "https://api1.binance.com/api/v3"; // Secondary Gateway
    private const string FuturesBaseUrl = "https://fapi.binance.com/fapi/v1"; // USDT-M Perpetual
    private const int MaxRequestsPerMinute = 1200;
    private const int RetryCount = 3;
    private const int RetryDelayMs = 800;
    private const int RateLimitBackoffMaxSeconds = 30;

    public BinanceRestClient(HttpClient httpClient, ILogger<BinanceRestClient> logger)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _logger = logger;
        _rateLimiter = new SemaphoreSlim(10, 10); // Max 10 concurrent requests to Binance
    }

    public async Task<List<Ticker>> Get24hTickerAsync()
    {
        var json = await GetWithRetryAsync("/ticker/24hr");
        var rawData = JsonSerializer.Deserialize<List<BinanceTickerResponse>>(json);
        return rawData?.Select(MapToTicker).ToList() ?? new List<Ticker>();
    }

    public async Task<Ticker> Get24hTickerAsync(string symbol)
    {
        var json = await GetWithRetryAsync($"/ticker/24hr?symbol={symbol.ToUpper()}");
        var rawData = JsonSerializer.Deserialize<BinanceTickerResponse>(json);
        return rawData != null ? MapToTicker(rawData) : new Ticker();
    }

    public async Task<decimal> GetPriceAsync(string symbol)
    {
        var json = await GetWithRetryAsync($"/ticker/price?symbol={symbol.ToUpper()}");
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        var priceStr = data.GetProperty("price").GetString();
        return decimal.Parse(priceStr ?? "0", CultureInfo.InvariantCulture);
    }

    public async Task<List<Kline>> GetKlinesAsync(string symbol, string interval, int limit = 100)
    {
        var json = await GetWithRetryAsync($"/klines?symbol={symbol.ToUpper()}&interval={interval}&limit={limit}");
        var rawData = JsonSerializer.Deserialize<List<List<JsonElement>>>(json);
        
        var klines = new List<Kline>();
        if (rawData == null) return klines;

        foreach (var item in rawData)
        {
            klines.Add(new Kline
            {
                Symbol = symbol.ToUpper(),
                Interval = interval,
                OpenTime = item[0].GetInt64(),
                Open = decimal.Parse(item[1].GetString() ?? "0", CultureInfo.InvariantCulture),
                High = decimal.Parse(item[2].GetString() ?? "0", CultureInfo.InvariantCulture),
                Low = decimal.Parse(item[3].GetString() ?? "0", CultureInfo.InvariantCulture),
                Close = decimal.Parse(item[4].GetString() ?? "0", CultureInfo.InvariantCulture),
                Volume = decimal.Parse(item[5].GetString() ?? "0", CultureInfo.InvariantCulture),
                CloseTime = item[6].GetInt64(),
                QuoteAssetVolume = decimal.Parse(item[7].GetString() ?? "0", CultureInfo.InvariantCulture),
                NumberOfTrades = item[8].GetInt32(),
                TakerBuyBaseAssetVolume = decimal.Parse(item[9].GetString() ?? "0", CultureInfo.InvariantCulture),
                TakerBuyQuoteAssetVolume = decimal.Parse(item[10].GetString() ?? "0", CultureInfo.InvariantCulture),
                IsClosed = true
            });
        }

        return klines;
    }

    public async Task<OrderBook> GetOrderBookAsync(string symbol, int limit = 20)
    {
        var json = await GetWithRetryAsync($"/depth?symbol={symbol.ToUpper()}&limit={limit}");
        var data = JsonSerializer.Deserialize<JsonElement>(json);

        var orderBook = new OrderBook
        {
            Symbol = symbol.ToUpper(),
            LastUpdateId = data.GetProperty("lastUpdateId").GetInt64()
        };

        foreach (var bid in data.GetProperty("bids").EnumerateArray())
        {
            orderBook.Bids.Add(new OrderBookEntry
            {
                Price = decimal.Parse(bid[0].GetString() ?? "0", CultureInfo.InvariantCulture),
                Quantity = decimal.Parse(bid[1].GetString() ?? "0", CultureInfo.InvariantCulture)
            });
        }

        foreach (var ask in data.GetProperty("asks").EnumerateArray())
        {
            orderBook.Asks.Add(new OrderBookEntry
            {
                Price = decimal.Parse(ask[0].GetString() ?? "0", CultureInfo.InvariantCulture),
                Quantity = decimal.Parse(ask[1].GetString() ?? "0", CultureInfo.InvariantCulture)
            });
        }

        return orderBook;
    }

    public async Task<List<Trade>> GetRecentTradesAsync(string symbol, int limit = 100)
    {
        var json = await GetWithRetryAsync($"/trades?symbol={symbol.ToUpper()}&limit={limit}");
        var rawData = JsonSerializer.Deserialize<List<BinanceTradeResponse>>(json);
        
        return rawData?.Select(t => new Trade
        {
            Symbol = symbol.ToUpper(),
            Id = t.id,
            Price = decimal.Parse(t.price ?? "0", CultureInfo.InvariantCulture),
            Quantity = decimal.Parse(t.qty ?? "0", CultureInfo.InvariantCulture),
            Time = t.time,
            IsBuyerMaker = t.isBuyerMaker,
            IsBestMatch = t.isBestMatch
        }).ToList() ?? new List<Trade>();
    }

    /// <summary>Kaldıraç türevleri (USDT-M perpetual) 24h ticker. Spot taraması ile karşılaştırma için.</summary>
    public async Task<List<Ticker>> Get24hFuturesTickerAsync()
    {
        var json = await GetFuturesWithRetryAsync("/ticker/24hr");
        var rawData = JsonSerializer.Deserialize<List<BinanceTickerResponse>>(json);
        return rawData?.Select(MapToTicker).ToList() ?? new List<Ticker>();
    }

    /// <summary>Futures funding rate (son değer). % cinsinden döner (örn. 0.01 = %0.01).</summary>
    public async Task<decimal> GetFundingRateAsync(string symbol)
    {
        var json = await GetFuturesWithRetryAsync($"/fundingRate?symbol={symbol.ToUpper()}&limit=1");
        var arr = JsonSerializer.Deserialize<List<JsonElement>>(json);
        if (arr == null || arr.Count == 0) return 0;
        var rateStr = arr[0].GetProperty("fundingRate").GetString();
        return decimal.TryParse(rateStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var r) ? r * 100m : 0;
    }

    /// <summary>Futures açık pozisyon (open interest) kontrat adedi.</summary>
    public async Task<decimal> GetOpenInterestAsync(string symbol)
    {
        var json = await GetFuturesWithRetryAsync($"/openInterest?symbol={symbol.ToUpper()}");
        var doc = JsonSerializer.Deserialize<JsonElement>(json);
        var oiStr = doc.GetProperty("openInterest").GetString();
        return decimal.TryParse(oiStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var oi) ? oi : 0;
    }

    private async Task<string> GetFuturesWithRetryAsync(string endpoint)
    {
        for (int attempt = 0; attempt < RetryCount; attempt++)
        {
            try
            {
                await _rateLimiter.WaitAsync();
                try
                {
                    var requestUrl = FuturesBaseUrl + endpoint;
                    var response = await _httpClient.GetAsync(requestUrl);
                    if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(Math.Min(60, (attempt + 1) * 2)));
                        continue;
                    }
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
                finally { _rateLimiter.Release(); }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Futures API attempt {Attempt}", attempt + 1);
                if (attempt == RetryCount - 1) throw;
                await Task.Delay(RetryDelayMs * (attempt + 1));
            }
        }
        throw new Exception("Futures API failed after retries");
    }

    private async Task<string> GetWithRetryAsync(string endpoint)
    {
        string currentBase = BaseUrl;
        
        for (int attempt = 0; attempt < RetryCount; attempt++)
        {
            try
            {
                await _rateLimiter.WaitAsync();
                
                try
                {
                    // Failover logic: Second attempt and onwards uses the failover gateway
                    if (attempt > 0) currentBase = FailoverUrl;

                    var requestUrl = currentBase + endpoint;
                    var response = await _httpClient.GetAsync(requestUrl);
                    
                    if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        int backoffSec = RateLimitBackoffMaxSeconds;
                        if (response.Headers.RetryAfter?.Delta is { } delta)
                            backoffSec = Math.Min(RateLimitBackoffMaxSeconds, (int)delta.TotalSeconds);
                        else if (response.Headers.RetryAfter?.Date is { } retryDate)
                            backoffSec = Math.Min(RateLimitBackoffMaxSeconds, (int)(retryDate - DateTimeOffset.UtcNow).TotalSeconds);
                        else
                            backoffSec = Math.Min(RateLimitBackoffMaxSeconds, (int)Math.Pow(2, attempt + 1));
                        if (backoffSec < 1) backoffSec = 2;
                        _logger.LogWarning("Rate limit (429) at {Base}. Backoff {Sec}s (attempt {Attempt}).", currentBase, backoffSec, attempt + 1);
                        await Task.Delay(TimeSpan.FromSeconds(backoffSec));
                        continue;
                    }

                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
                finally
                {
                    _rateLimiter.Release();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API request failed at {Base} (attempt {Attempt}/{Max})", currentBase, attempt + 1, RetryCount);
                
                if (attempt == RetryCount - 1)
                    throw;
                    
                await Task.Delay(RetryDelayMs * (attempt + 1));
            }
        }

        throw new Exception("Failed to get data from multiple gateways after retries");
    }

    private Ticker MapToTicker(BinanceTickerResponse raw)
    {
        return new Ticker
        {
            Symbol = raw.symbol,
            LastPrice = decimal.Parse(raw.lastPrice ?? "0", CultureInfo.InvariantCulture),
            PriceChange = decimal.Parse(raw.priceChange ?? "0", CultureInfo.InvariantCulture),
            PriceChangePercent = decimal.Parse(raw.priceChangePercent ?? "0", CultureInfo.InvariantCulture),
            HighPrice = decimal.Parse(raw.highPrice ?? "0", CultureInfo.InvariantCulture),
            LowPrice = decimal.Parse(raw.lowPrice ?? "0", CultureInfo.InvariantCulture),
            Volume = decimal.Parse(raw.volume ?? "0", CultureInfo.InvariantCulture),
            QuoteVolume = decimal.Parse(raw.quoteVolume ?? "0", CultureInfo.InvariantCulture),
            OpenTime = raw.openTime,
            CloseTime = raw.closeTime,
            Count = raw.count
        };
    }

    // Binance API response models
    private class BinanceTickerResponse
    {
        public string symbol { get; set; } = "";
        public string priceChange { get; set; } = "0";
        public string priceChangePercent { get; set; } = "0";
        public string lastPrice { get; set; } = "0";
        public string highPrice { get; set; } = "0";
        public string lowPrice { get; set; } = "0";
        public string volume { get; set; } = "0";
        public string quoteVolume { get; set; } = "0";
        public long openTime { get; set; }
        public long closeTime { get; set; }
        public int count { get; set; }
    }

    private class BinanceTradeResponse
    {
        public long id { get; set; }
        public string price { get; set; } = "0";
        public string qty { get; set; } = "0";
        public long time { get; set; }
        public bool isBuyerMaker { get; set; }
        public bool isBestMatch { get; set; }
    }
}
