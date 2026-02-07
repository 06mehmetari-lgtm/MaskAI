using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Plan 3.2 / 4.2: Order book'tan anlık metrikler (spread, pressure, depth USDT).
/// CoinAnalyzer veya UI tarafında OrderBook ile tek başına kullanılabilir.
/// </summary>
public static class OrderBookAnalyticsService
{
    /// <summary>Derinlik analiz sonucu.</summary>
    public record OrderBookMetrics(
        decimal SpreadBps,
        decimal Imbalance,
        decimal Pressure,
        decimal WeightedMid,
        decimal DepthUsdt05Pct
    );

    /// <summary>Order book'tan spread bps, imbalance, pressure, weighted mid, depth USDT (0.5%) hesaplar.</summary>
    public static OrderBookMetrics Compute(OrderBook depth, decimal? midPriceOverride = null)
    {
        if (depth == null || !depth.Bids.Any() || !depth.Asks.Any())
            return new OrderBookMetrics(0, 1, 0, 0, 0);

        decimal bestBid = depth.Bids.First().Price;
        decimal bestAsk = depth.Asks.First().Price;
        decimal mid = midPriceOverride ?? (bestBid + bestAsk) / 2;
        if (mid <= 0) return new OrderBookMetrics(0, 1, 0, mid, 0);

        decimal spreadBps = Math.Round((bestAsk - bestBid) / mid * 10000m, 2);
        decimal bidVol = depth.Bids.Sum(b => b.Quantity);
        decimal askVol = depth.Asks.Sum(a => a.Quantity);
        decimal totalVol = bidVol + askVol;
        decimal imbalance = askVol > 0 ? bidVol / askVol : 1m;
        decimal pressure = totalVol > 0 ? Math.Round((bidVol - askVol) / totalVol, 4) : 0;

        decimal weightedNum = depth.Bids.Sum(b => b.Price * b.Quantity) + depth.Asks.Sum(a => a.Price * a.Quantity);
        decimal weightedDen = bidVol + askVol;
        decimal weightedMid = weightedDen > 0 ? weightedNum / weightedDen : mid;

        decimal low = mid * 0.995m;
        decimal high = mid * 1.005m;
        decimal depthUsdt = depth.Bids.Where(b => b.Price >= low).Sum(b => b.Price * b.Quantity)
            + depth.Asks.Where(a => a.Price <= high).Sum(a => a.Price * a.Quantity);

        return new OrderBookMetrics(spreadBps, imbalance, pressure, Math.Round(weightedMid, 8), Math.Round(depthUsdt, 2));
    }
}
