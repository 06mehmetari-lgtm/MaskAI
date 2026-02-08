using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAl_UI.Services;

/// <summary>
/// IBinanceRestClient dekoratörü: TESTUSDT için TestCoinService fiyatı ve sentetik order book döndürür;
/// diğer semboller gerçek Binance client'a yönlendirilir.
/// </summary>
public class TestCoinAwareBinanceDecorator : IBinanceRestClient
{
    private readonly IBinanceRestClient _inner;
    private readonly TestCoinService _testCoin;

    public TestCoinAwareBinanceDecorator(IBinanceRestClient inner, TestCoinService testCoin)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _testCoin = testCoin ?? throw new ArgumentNullException(nameof(testCoin));
    }

    public Task<List<Ticker>> Get24hTickerAsync()
    {
        return _inner.Get24hTickerAsync();
    }

    public Task<Ticker> Get24hTickerAsync(string symbol)
    {
        if (string.Equals(symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase))
        {
            decimal price = _testCoin.GetPrice();
            var ticker = new Ticker
            {
                Symbol = TestCoinService.TestSymbol,
                LastPrice = price,
                PriceChange = 0,
                PriceChangePercent = 0,
                HighPrice = price * 1.02m,
                LowPrice = price * 0.98m,
                Volume = 1_000_000m,
                QuoteVolume = price * 1_000_000m,
                Count = 1000
            };
            return Task.FromResult(ticker);
        }
        return _inner.Get24hTickerAsync(symbol);
    }

    public Task<decimal> GetPriceAsync(string symbol)
    {
        if (string.Equals(symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(_testCoin.GetPrice());
        return _inner.GetPriceAsync(symbol);
    }

    public Task<List<Kline>> GetKlinesAsync(string symbol, string interval, int limit = 100)
    {
        if (string.Equals(symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase))
        {
            decimal price = _testCoin.PeekPrice();
            var klines = new List<Kline>();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            for (int i = limit - 1; i >= 0; i--)
            {
                decimal noise = (decimal)((i % 10 - 5) * 0.001);
                decimal o = price * (1 + noise);
                decimal c = o * (1 + (decimal)((i % 7 - 3) * 0.0005));
                klines.Add(new Kline
                {
                    Symbol = TestCoinService.TestSymbol,
                    Interval = interval,
                    OpenTime = now - (i + 1) * 3600000,
                    CloseTime = now - i * 3600000,
                    Open = o,
                    High = Math.Max(o, c) * 1.002m,
                    Low = Math.Min(o, c) * 0.998m,
                    Close = c,
                    Volume = 1000m,
                    QuoteAssetVolume = c * 1000m,
                    NumberOfTrades = 100,
                    IsClosed = true
                });
            }
            return Task.FromResult(klines);
        }
        return _inner.GetKlinesAsync(symbol, interval, limit);
    }

    public Task<OrderBook> GetOrderBookAsync(string symbol, int limit = 20)
    {
        if (string.Equals(symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase))
        {
            decimal mid = _testCoin.PeekPrice();
            decimal step = mid * 0.0001m;
            if (step < 0.00000001m) step = 0.00000001m;
            var ob = new OrderBook
            {
                Symbol = TestCoinService.TestSymbol,
                LastUpdateId = DateTime.UtcNow.Ticks,
                Timestamp = DateTime.UtcNow
            };
            for (int i = 0; i < Math.Min(limit, 20); i++)
            {
                ob.Bids.Add(new OrderBookEntry { Price = mid - (i + 1) * step, Quantity = 10000m });
                ob.Asks.Add(new OrderBookEntry { Price = mid + (i + 1) * step, Quantity = 10000m });
            }
            return Task.FromResult(ob);
        }
        return _inner.GetOrderBookAsync(symbol, limit);
    }

    public Task<List<Trade>> GetRecentTradesAsync(string symbol, int limit = 100)
    {
        if (string.Equals(symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(new List<Trade>());
        return _inner.GetRecentTradesAsync(symbol, limit);
    }

    public Task<List<Ticker>> Get24hFuturesTickerAsync()
    {
        return _inner.Get24hFuturesTickerAsync();
    }

    public Task<decimal> GetFundingRateAsync(string symbol)
    {
        return _inner.GetFundingRateAsync(symbol);
    }

    public Task<decimal> GetOpenInterestAsync(string symbol)
    {
        return _inner.GetOpenInterestAsync(symbol);
    }
}
