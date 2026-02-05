using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

public class BinanceRestClient : Interfaces.IBinanceRestClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BinanceRestClient> _logger;
    private readonly SemaphoreSlim _rateLimiter;
    private const string BaseUrl = "https://api.binance.com/api/v3";
    private const int MaxRequestsPerMinute = 1200;
    private const int RetryCount = 3;
    private const int RetryDelayMs = 1000;

    public BinanceRestClient(HttpClient httpClient, ILogger<BinanceRestClient> logger)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _logger = logger;
        _rateLimiter = new SemaphoreSlim(MaxRequestsPerMinute / 60, MaxRequestsPerMinute / 60); // ~20 req/sec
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
        return data.GetProperty("price").GetDecimal();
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
                Open = decimal.Parse(item[1].GetString() ?? "0"),
                High = decimal.Parse(item[2].GetString() ?? "0"),
                Low = decimal.Parse(item[3].GetString() ?? "0"),
                Close = decimal.Parse(item[4].GetString() ?? "0"),
                Volume = decimal.Parse(item[5].GetString() ?? "0"),
                CloseTime = item[6].GetInt64(),
                QuoteAssetVolume = decimal.Parse(item[7].GetString() ?? "0"),
                NumberOfTrades = item[8].GetInt32(),
                TakerBuyBaseAssetVolume = decimal.Parse(item[9].GetString() ?? "0"),
                TakerBuyQuoteAssetVolume = decimal.Parse(item[10].GetString() ?? "0"),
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
                Price = decimal.Parse(bid[0].GetString() ?? "0"),
                Quantity = decimal.Parse(bid[1].GetString() ?? "0")
            });
        }

        foreach (var ask in data.GetProperty("asks").EnumerateArray())
        {
            orderBook.Asks.Add(new OrderBookEntry
            {
                Price = decimal.Parse(ask[0].GetString() ?? "0"),
                Quantity = decimal.Parse(ask[1].GetString() ?? "0")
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
            Price = t.price,
            Quantity = t.qty,
            Time = t.time,
            IsBuyerMaker = t.isBuyerMaker,
            IsBestMatch = t.isBestMatch
        }).ToList() ?? new List<Trade>();
    }

    private async Task<string> GetWithRetryAsync(string endpoint)
    {
        for (int attempt = 0; attempt < RetryCount; attempt++)
        {
            try
            {
                await _rateLimiter.WaitAsync();
                
                try
                {
                    var response = await _httpClient.GetAsync(endpoint);
                    
                    if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        _logger.LogWarning("Rate limit hit, waiting...");
                        await Task.Delay(RetryDelayMs * (attempt + 1));
                        continue;
                    }

                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
                finally
                {
                    // Release after 1 second to maintain rate limit
                    _ = Task.Delay(1000).ContinueWith(_ => _rateLimiter.Release());
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Binance API request failed (attempt {Attempt}/{Max})", attempt + 1, RetryCount);
                
                if (attempt == RetryCount - 1)
                    throw;
                    
                await Task.Delay(RetryDelayMs * (attempt + 1));
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning(ex, "Binance API timeout (attempt {Attempt}/{Max})", attempt + 1, RetryCount);
                
                if (attempt == RetryCount - 1)
                    throw;
                    
                await Task.Delay(RetryDelayMs);
            }
        }

        throw new Exception("Failed to get data from Binance after retries");
    }

    private Ticker MapToTicker(BinanceTickerResponse raw)
    {
        return new Ticker
        {
            Symbol = raw.symbol,
            LastPrice = raw.lastPrice,
            PriceChange = raw.priceChange,
            PriceChangePercent = raw.priceChangePercent,
            HighPrice = raw.highPrice,
            LowPrice = raw.lowPrice,
            Volume = raw.volume,
            QuoteVolume = raw.quoteVolume,
            OpenTime = raw.openTime,
            CloseTime = raw.closeTime,
            Count = raw.count
        };
    }

    // Binance API response models
    private class BinanceTickerResponse
    {
        public string symbol { get; set; } = "";
        public decimal priceChange { get; set; }
        public decimal priceChangePercent { get; set; }
        public decimal lastPrice { get; set; }
        public decimal highPrice { get; set; }
        public decimal lowPrice { get; set; }
        public decimal volume { get; set; }
        public decimal quoteVolume { get; set; }
        public long openTime { get; set; }
        public long closeTime { get; set; }
        public int count { get; set; }
    }

    private class BinanceTradeResponse
    {
        public long id { get; set; }
        public decimal price { get; set; }
        public decimal qty { get; set; }
        public long time { get; set; }
        public bool isBuyerMaker { get; set; }
        public bool isBestMatch { get; set; }
    }
}
