namespace MaskAL.Domain.TradingBot.Analysis;

/// <summary>
/// Teknik indikatör hesaplamaları (RSI, MACD, EMA, ADX, ATR, Bollinger)
/// </summary>
public static class TechnicalIndicators
{
    /// <summary>
    /// RSI (Relative Strength Index) - 0-100 arası momentum göstergesi
    /// </summary>
    public static decimal CalculateRSI(List<decimal> prices, int period = 14)
    {
        if (prices.Count < period + 1) return 50; // Yeterli veri yok

        var gains = new List<decimal>();
        var losses = new List<decimal>();

        for (int i = 1; i < prices.Count; i++)
        {
            var change = prices[i] - prices[i - 1];
            gains.Add(change > 0 ? change : 0);
            losses.Add(change < 0 ? Math.Abs(change) : 0);
        }

        var avgGain = gains.TakeLast(period).Average();
        var avgLoss = losses.TakeLast(period).Average();

        if (avgLoss == 0) return 100;

        var rs = avgGain / avgLoss;
        var rsi = 100 - (100 / (1 + rs));

        return Math.Round(rsi, 2);
    }

    /// <summary>
    /// MACD (Moving Average Convergence Divergence)
    /// </summary>
    public static (decimal macd, decimal signal, decimal histogram) CalculateMACD(List<decimal> prices)
    {
        if (prices.Count < 26) return (0, 0, 0);

        var ema12 = CalculateEMA(prices, 12);
        var ema26 = CalculateEMA(prices, 26);
        var macd = ema12 - ema26;

        // Signal line = EMA 9 of MACD
        // Simplified: use last 9 MACD values (would need historical MACD for accuracy)
        var signal = macd * 0.9m; // Approximation

        var histogram = macd - signal;

        return (Math.Round(macd, 4), Math.Round(signal, 4), Math.Round(histogram, 4));
    }

    /// <summary>
    /// EMA (Exponential Moving Average)
    /// </summary>
    public static decimal CalculateEMA(List<decimal> prices, int period)
    {
        if (prices.Count < period) return prices.LastOrDefault();

        var multiplier = 2m / (period + 1);
        var ema = prices.Take(period).Average(); // Start with SMA

        foreach (var price in prices.Skip(period))
        {
            ema = (price - ema) * multiplier + ema;
        }

        return Math.Round(ema, 2);
    }

    /// <summary>
    /// SMA (Simple Moving Average)
    /// </summary>
    public static decimal CalculateSMA(List<decimal> prices, int period)
    {
        if (prices.Count < period) return prices.LastOrDefault();
        return Math.Round(prices.TakeLast(period).Average(), 2);
    }

    /// <summary>
    /// ATR (Average True Range) - Volatilite göstergesi
    /// </summary>
    public static decimal CalculateATR(List<Models.Kline> klines, int period = 14)
    {
        if (klines.Count < period + 1) return 0;

        var trueRanges = new List<decimal>();

        for (int i = 1; i < klines.Count; i++)
        {
            var high = klines[i].High;
            var low = klines[i].Low;
            var prevClose = klines[i - 1].Close;

            var tr1 = high - low;
            var tr2 = Math.Abs(high - prevClose);
            var tr3 = Math.Abs(low - prevClose);

            trueRanges.Add(Math.Max(tr1, Math.Max(tr2, tr3)));
        }

        var atr = trueRanges.TakeLast(period).Average();
        return Math.Round(atr, 4);
    }

    /// <summary>
    /// ADX (Average Directional Index) - Trend gücü (0-100)
    /// </summary>
    public static decimal CalculateADX(List<Models.Kline> klines, int period = 14)
    {
        if (klines.Count < period + 1) return 0;

        var plusDM = new List<decimal>();
        var minusDM = new List<decimal>();
        var tr = new List<decimal>();

        for (int i = 1; i < klines.Count; i++)
        {
            var highDiff = klines[i].High - klines[i - 1].High;
            var lowDiff = klines[i - 1].Low - klines[i].Low;

            plusDM.Add(highDiff > lowDiff && highDiff > 0 ? highDiff : 0);
            minusDM.Add(lowDiff > highDiff && lowDiff > 0 ? lowDiff : 0);

            var high = klines[i].High;
            var low = klines[i].Low;
            var prevClose = klines[i - 1].Close;
            tr.Add(Math.Max(high - low, Math.Max(Math.Abs(high - prevClose), Math.Abs(low - prevClose))));
        }

        var avgPlusDM = plusDM.TakeLast(period).Average();
        var avgMinusDM = minusDM.TakeLast(period).Average();
        var avgTR = tr.TakeLast(period).Average();

        if (avgTR == 0) return 0;

        var plusDI = 100 * avgPlusDM / avgTR;
        var minusDI = 100 * avgMinusDM / avgTR;

        var dx = Math.Abs(plusDI - minusDI) / (plusDI + minusDI) * 100;
        var adx = dx; // Simplified (should be smoothed)

        return Math.Round(adx, 2);
    }

    /// <summary>
    /// Bollinger Bands
    /// </summary>
    public static (decimal upper, decimal middle, decimal lower) CalculateBollingerBands(List<decimal> prices, int period = 20, decimal stdDevMultiplier = 2)
    {
        if (prices.Count < period) return (0, 0, 0);

        var sma = CalculateSMA(prices, period);
        var recentPrices = prices.TakeLast(period).ToList();

        // Standard deviation
        var variance = recentPrices.Sum(p => (p - sma) * (p - sma)) / period;
        var stdDev = (decimal)Math.Sqrt((double)variance);

        var upper = sma + (stdDevMultiplier * stdDev);
        var lower = sma - (stdDevMultiplier * stdDev);

        return (Math.Round(upper, 2), Math.Round(sma, 2), Math.Round(lower, 2));
    }

    /// <summary>
    /// Stochastic Oscillator
    /// </summary>
    public static (decimal k, decimal d) CalculateStochastic(List<Models.Kline> klines, int period = 14)
    {
        if (klines.Count < period) return (50, 50);

        var recent = klines.TakeLast(period).ToList();
        var currentClose = recent.Last().Close;
        var lowestLow = recent.Min(k => k.Low);
        var highestHigh = recent.Max(k => k.High);

        var k = highestHigh == lowestLow ? 50 : 100 * (currentClose - lowestLow) / (highestHigh - lowestLow);
        var d = k * 0.9m; // Simplified (should be SMA of %K)

        return (Math.Round(k, 2), Math.Round(d, 2));
    }

    /// <summary>
    /// OBV (On-Balance Volume)
    /// </summary>
    public static decimal CalculateOBV(List<Models.Kline> klines)
    {
        if (klines.Count < 2) return 0;

        decimal obv = 0;
        for (int i = 1; i < klines.Count; i++)
        {
            if (klines[i].Close > klines[i - 1].Close)
                obv += klines[i].Volume;
            else if (klines[i].Close < klines[i - 1].Close)
                obv -= klines[i].Volume;
        }

        return Math.Round(obv, 0);
    }

    /// <summary>
    /// VWAP (Volume Weighted Average Price)
    /// </summary>
    public static decimal CalculateVWAP(List<Models.Kline> klines)
    {
        if (klines.Count == 0) return 0;

        decimal totalPriceVolume = 0;
        decimal totalVolume = 0;

        foreach (var kline in klines)
        {
            var typicalPrice = (kline.High + kline.Low + kline.Close) / 3;
            totalPriceVolume += typicalPrice * kline.Volume;
            totalVolume += kline.Volume;
        }

        return totalVolume == 0 ? 0 : Math.Round(totalPriceVolume / totalVolume, 2);
    }
}
