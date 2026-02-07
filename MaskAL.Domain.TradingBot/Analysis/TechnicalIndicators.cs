using System.Runtime.CompilerServices;

namespace MaskAL.Domain.TradingBot.Analysis;

/// <summary>
/// Institutional-grade technical analysis engine: deterministic, high-precision indicators for Phase 9 scoring and signals.
/// </summary>
/// <remarks>Thread-safe; does not mutate input lists. Safe defaults on insufficient data.</remarks>
public static class TechnicalIndicators
{
    private const int DefaultRounding = 4;
    private static readonly decimal Epsilon = 0.0000001m;

    #region Core Helpers

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static decimal SafeDivide(decimal a, decimal b, decimal fallback = 0)
    {
        if (b == 0 || Math.Abs(b) < Epsilon) return fallback;
        return a / b;
    }

    private static decimal SafeRound(decimal value, int decimals = DefaultRounding)
    {
        return Math.Round(value, decimals, MidpointRounding.ToEven);
    }

    /// <summary>Normalizes raw volatility (e.g. ATR or stdDev) to a 0–1 scale for scoring; safe against zero scale.</summary>
    private static decimal NormalizeVolatility(decimal raw, decimal scale)
    {
        if (scale <= 0 || raw <= 0) return 0;
        decimal ratio = raw / scale;
        return ratio > 1 ? 1 : ratio;
    }

    /// <summary>Normalizes trend strength (e.g. ADX 0–100) to 0–1 for AI confidence.</summary>
    private static decimal NormalizeTrendStrength(decimal adxRaw)
    {
        if (adxRaw <= 0) return 0;
        if (adxRaw >= 100) return 1;
        return adxRaw / 100m;
    }

    /// <summary>Optional indicator confidence from R² and consistency; 0–1 scale.</summary>
    private static decimal IndicatorConfidence(decimal r2, decimal slopeConsistency = 1)
    {
        r2 = Math.Clamp(r2, 0, 1);
        return SafeRound(r2 * Math.Clamp(slopeConsistency, 0, 1), 4);
    }

    /// <summary>Returns a copy of the list for indexing; does not mutate original.</summary>
    private static List<T> CopyForRead<T>(List<T> source)
    {
        if (source == null || source.Count == 0) return new List<T>();
        var c = new List<T>(source.Count);
        for (int i = 0; i < source.Count; i++) c.Add(source[i]);
        return c;
    }

    #endregion

    #region Trend Indicators

    /// <summary>SMA (Simple Moving Average) — arithmetic mean of last <paramref name="period"/> prices.</summary>
    public static decimal CalculateSMA(List<decimal> prices, int period)
    {
        if (prices == null || period <= 0) return 0;
        int n = prices.Count;
        if (n < period) return n > 0 ? SafeRound(prices[n - 1], 2) : 0;
        decimal sum = 0;
        for (int i = n - period; i < n; i++) sum += prices[i];
        return SafeRound(SafeDivide(sum, period, prices[n - 1]), 2);
    }

    /// <summary>EMA (Exponential Moving Average) — exponential smoothing with multiplier 2/(period+1).</summary>
    public static decimal CalculateEMA(List<decimal> prices, int period)
    {
        if (prices == null || period <= 0) return 0;
        int n = prices.Count;
        if (n < period) return n > 0 ? SafeRound(prices[n - 1], 2) : 0;
        decimal mult = 2m / (period + 1);
        decimal ema = 0;
        for (int i = 0; i < period; i++) ema += prices[i];
        ema /= period;
        for (int i = period; i < n; i++)
            ema = (prices[i] - ema) * mult + ema;
        return SafeRound(ema, 2);
    }

    /// <summary>MACD (Moving Average Convergence Divergence): line, signal (EMA 9 of MACD), histogram. Deterministic.</summary>
    public static (decimal macd, decimal signal, decimal histogram) CalculateMACD(List<decimal> prices)
    {
        if (prices == null || prices.Count < 26) return (0, 0, 0);
        int n = prices.Count;
        decimal ema12 = 0, ema26 = 0;
        for (int i = 0; i < 26; i++) ema26 += prices[i];
        ema26 /= 26;
        for (int i = 0; i < 12; i++) ema12 += prices[i];
        ema12 /= 12;
        decimal mult12 = 2m / 13, mult26 = 2m / 27;
        var macdList = new List<decimal>(Math.Max(0, n - 25));
        for (int i = 12; i < n; i++)
        {
            ema12 = (prices[i] - ema12) * mult12 + ema12;
            if (i >= 26)
            {
                ema26 = (prices[i] - ema26) * mult26 + ema26;
                macdList.Add(ema12 - ema26);
            }
        }
        if (macdList.Count == 0) return (0, 0, 0);
        decimal lastMacd = macdList[macdList.Count - 1];
        decimal signal = lastMacd;
        if (macdList.Count >= 9)
        {
            decimal k = 2m / 10;
            signal = 0;
            for (int i = 0; i < 9; i++) signal += macdList[macdList.Count - 9 + i];
            signal /= 9;
            for (int i = macdList.Count - 9; i < macdList.Count; i++)
                signal = (macdList[i] - signal) * k + signal;
        }
        decimal hist = lastMacd - signal;
        return (SafeRound(lastMacd, 4), SafeRound(signal, 4), SafeRound(hist, 4));
    }

    /// <summary>Bollinger Bands: upper/middle (SMA) / lower; middle = SMA(period), bands at ±(mult * stdDev).</summary>
    public static (decimal upper, decimal middle, decimal lower) CalculateBollingerBands(List<decimal> prices, int period = 20, decimal stdDevMultiplier = 2)
    {
        if (prices == null || period <= 0 || stdDevMultiplier < 0) return (0, 0, 0);
        int n = prices.Count;
        if (n < period) return (0, 0, 0);
        decimal sum = 0;
        int start = n - period;
        for (int i = start; i < n; i++) sum += prices[i];
        decimal middle = sum / period;
        decimal variance = 0;
        for (int i = start; i < n; i++)
        {
            decimal d = prices[i] - middle;
            variance += d * d;
        }
        variance = SafeDivide(variance, period, 0);
        decimal stdDev = variance <= 0 ? 0 : (decimal)Math.Sqrt((double)variance);
        decimal half = stdDevMultiplier * stdDev;
        return (SafeRound(middle + half, 2), SafeRound(middle, 2), SafeRound(middle - half, 2));
    }

    /// <summary>ADX (Average Directional Index) — Wilder smoothing; trend strength 0–100. Phase 9 AA/AAA.</summary>
    public static decimal CalculateADX(List<Models.Kline> klines, int period = 14)
    {
        if (klines == null || klines.Count < period + 1) return 0;
        int n = klines.Count;
        var plusDM = new List<decimal>(n - 1);
        var minusDM = new List<decimal>(n - 1);
        var tr = new List<decimal>(n - 1);
        for (int i = 1; i < n; i++)
        {
            decimal highDiff = klines[i].High - klines[i - 1].High;
            decimal lowDiff = klines[i - 1].Low - klines[i].Low;
            plusDM.Add(highDiff > lowDiff && highDiff > 0 ? highDiff : 0);
            minusDM.Add(lowDiff > highDiff && lowDiff > 0 ? lowDiff : 0);
            decimal h = klines[i].High, l = klines[i].Low, pc = klines[i - 1].Close;
            tr.Add(Math.Max(h - l, Math.Max(Math.Abs(h - pc), Math.Abs(l - pc))));
        }
        decimal wilder = 1m / period;
        decimal smPlus = 0, smMinus = 0, smTR = 0;
        for (int i = 0; i < period; i++)
        {
            smPlus += plusDM[i];
            smMinus += minusDM[i];
            smTR += tr[i];
        }
        if (smTR <= 0) smTR = Epsilon;
        decimal prevPlusDI = 100 * smPlus / smTR;
        decimal prevMinusDI = 100 * smMinus / smTR;
        decimal sumDI = prevPlusDI + prevMinusDI;
        decimal prevDX = sumDI > 0 ? Math.Abs(prevPlusDI - prevMinusDI) / sumDI * 100 : 0;
        decimal adx = prevDX;
        for (int i = period; i < plusDM.Count; i++)
        {
            smPlus = smPlus - smPlus * wilder + plusDM[i];
            smMinus = smMinus - smMinus * wilder + minusDM[i];
            smTR = smTR - smTR * wilder + tr[i];
            if (smTR <= 0) smTR = Epsilon;
            decimal plusDI = 100 * smPlus / smTR;
            decimal minusDI = 100 * smMinus / smTR;
            sumDI = plusDI + minusDI;
            decimal dx = sumDI > 0 ? Math.Abs(plusDI - minusDI) / sumDI * 100 : 0;
            adx = adx * (1 - wilder) + dx * wilder;
        }
        return SafeRound(Math.Clamp(adx, 0, 100), 2);
    }

    /// <summary>Linear regression slope (trend direction/strength) over last 10 points.</summary>
    public static decimal CalculateRegressionSlope(List<decimal> values)
    {
        if (values == null || values.Count < 10) return 0;
        int n = Math.Min(10, values.Count);
        int start = values.Count - n;
        decimal sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
        for (int x = 0; x < n; x++)
        {
            decimal y = values[start + x];
            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumX2 += (decimal)x * x;
        }
        decimal denom = n * sumX2 - sumX * sumX;
        if (Math.Abs(denom) < Epsilon) return 0;
        return SafeRound((n * sumXY - sumX * sumY) / denom, 4);
    }

    /// <summary>Ichimoku Cloud: Tenkan, Kijun, Senkou A/B, Chikou.</summary>
    public static (decimal tenkan, decimal kijun, decimal senkouA, decimal senkouB, decimal chikou) CalculateIchimoku(List<Models.Kline> klines)
    {
        if (klines == null || klines.Count < 52) return (0, 0, 0, 0, 0);
        int n = klines.Count;
        decimal h9 = klines[n - 1].High, l9 = klines[n - 1].Low;
        for (int i = n - 9; i < n; i++)
        {
            if (klines[i].High > h9) h9 = klines[i].High;
            if (klines[i].Low < l9) l9 = klines[i].Low;
        }
        decimal tenkan = (h9 + l9) / 2;
        decimal h26 = klines[n - 1].High, l26 = klines[n - 1].Low;
        for (int i = n - 26; i < n; i++)
        {
            if (klines[i].High > h26) h26 = klines[i].High;
            if (klines[i].Low < l26) l26 = klines[i].Low;
        }
        decimal kijun = (h26 + l26) / 2;
        decimal senkouA = (tenkan + kijun) / 2;
        decimal h52 = klines[n - 1].High, l52 = klines[n - 1].Low;
        for (int i = n - 52; i < n; i++)
        {
            if (klines[i].High > h52) h52 = klines[i].High;
            if (klines[i].Low < l52) l52 = klines[i].Low;
        }
        decimal senkouB = (h52 + l52) / 2;
        decimal chikou = klines[n - 1].Close;
        return (SafeRound(tenkan, 4), SafeRound(kijun, 4), SafeRound(senkouA, 4), SafeRound(senkouB, 4), SafeRound(chikou, 4));
    }

    /// <summary>Pivot Points (classic) from previous day OHLC.</summary>
    public static (decimal P, decimal S1, decimal R1, decimal S2, decimal R2) CalculatePivotPoints(Models.Kline prevDay)
    {
        if (prevDay == null) return (0, 0, 0, 0, 0);
        decimal p = (prevDay.High + prevDay.Low + prevDay.Close) / 3;
        decimal r1 = 2 * p - prevDay.Low;
        decimal s1 = 2 * p - prevDay.High;
        decimal r2 = p + (prevDay.High - prevDay.Low);
        decimal s2 = p - (prevDay.High - prevDay.Low);
        return (SafeRound(p, 4), SafeRound(s1, 4), SafeRound(r1, 4), SafeRound(s2, 4), SafeRound(r2, 4));
    }

    #endregion

    #region Momentum Indicators

    /// <summary>RSI (Relative Strength Index) 0–100; period default 14. Safe when avgLoss=0 (returns 100).</summary>
    public static decimal CalculateRSI(List<decimal> prices, int period = 14)
    {
        if (prices == null || period <= 0) return 50;
        int n = prices.Count;
        if (n < period + 1) return 50;
        decimal sumGain = 0, sumLoss = 0;
        for (int i = n - period; i < n - 1; i++)
        {
            decimal ch = prices[i + 1] - prices[i];
            if (ch > 0) sumGain += ch;
            else if (ch < 0) sumLoss -= ch;
        }
        if (sumLoss == 0) return sumGain > 0 ? 100 : 50;
        decimal rs = SafeDivide(sumGain, sumLoss, 0);
        decimal rsi = 100 - SafeDivide(100, 1 + rs, 50);
        return SafeRound(Math.Clamp(rsi, 0, 100), 2);
    }

    /// <summary>Stochastic Oscillator %K and %D (simplified %D).</summary>
    public static (decimal k, decimal d) CalculateStochastic(List<Models.Kline> klines, int period = 14)
    {
        if (klines == null || klines.Count < period) return (50, 50);
        int n = klines.Count;
        decimal close = klines[n - 1].Close;
        decimal low = klines[n - 1].Low, high = klines[n - 1].High;
        for (int i = n - period; i < n; i++)
        {
            if (klines[i].Low < low) low = klines[i].Low;
            if (klines[i].High > high) high = klines[i].High;
        }
        if (high == low) return (50, 50);
        decimal k = SafeDivide(100 * (close - low), high - low, 50);
        k = Math.Clamp(k, 0, 100);
        decimal d = k * 0.9m;
        return (SafeRound(k, 2), SafeRound(d, 2));
    }

    /// <summary>Stochastic RSI — Stochastic applied to RSI series. New method; does not change existing API.</summary>
    public static (decimal k, decimal d) CalculateStochasticRSI(List<decimal> prices, int rsiPeriod = 14, int stochPeriod = 14)
    {
        if (prices == null || prices.Count < rsiPeriod + stochPeriod + 1) return (50, 50);
        int n = prices.Count;
        var rsiValues = new decimal[stochPeriod];
        for (int j = 0; j < stochPeriod; j++)
        {
            int end = n - 1 - j;
            int start = end - rsiPeriod - 1;
            if (start < 0) return (50, 50);
            decimal sumG = 0, sumL = 0;
            for (int i = start; i < end; i++)
            {
                decimal ch = prices[i + 1] - prices[i];
                if (ch > 0) sumG += ch;
                else if (ch < 0) sumL -= ch;
            }
            if (sumL == 0) rsiValues[j] = sumG > 0 ? 100 : 50;
            else rsiValues[j] = 100 - SafeDivide(100, 1 + SafeDivide(sumG, sumL, 0), 50);
        }
        decimal rsiLast = rsiValues[0];
        decimal minR = rsiLast, maxR = rsiLast;
        for (int i = 1; i < stochPeriod; i++)
        {
            if (rsiValues[i] < minR) minR = rsiValues[i];
            if (rsiValues[i] > maxR) maxR = rsiValues[i];
        }
        if (maxR == minR) return (50, 50);
        decimal stochK = SafeDivide(100 * (rsiLast - minR), maxR - minR, 50);
        stochK = Math.Clamp(stochK, 0, 100);
        decimal stochD = stochK * 0.9m;
        return (SafeRound(stochK, 2), SafeRound(stochD, 2));
    }

    /// <summary>ROC (Rate of Change) — percent change over period. New method.</summary>
    public static decimal CalculateROC(List<decimal> prices, int period = 10)
    {
        if (prices == null || period <= 0) return 0;
        int n = prices.Count;
        if (n < period + 1) return 0;
        decimal prev = prices[n - 1 - period];
        if (prev == 0) return 0;
        decimal roc = SafeDivide((prices[n - 1] - prev) * 100, prev, 0);
        return SafeRound(roc, 2);
    }

    /// <summary>CCI (Commodity Channel Index) — typical price deviation from SMA.</summary>
    public static decimal CalculateCCI(List<Models.Kline> klines, int period = 20)
    {
        if (klines == null || klines.Count < period) return 0;
        int n = klines.Count;
        decimal sumTp = 0;
        for (int i = n - period; i < n; i++)
            sumTp += (klines[i].High + klines[i].Low + klines[i].Close) / 3;
        decimal smaTp = sumTp / period;
        decimal sumDev = 0;
        for (int i = n - period; i < n; i++)
        {
            decimal tp = (klines[i].High + klines[i].Low + klines[i].Close) / 3;
            sumDev += Math.Abs(tp - smaTp);
        }
        decimal meanDev = sumDev / period;
        if (meanDev == 0) return 0;
        decimal lastTp = (klines[n - 1].High + klines[n - 1].Low + klines[n - 1].Close) / 3;
        decimal cci = (lastTp - smaTp) / (0.015m * meanDev);
        return SafeRound(cci, 2);
    }

    #endregion

    #region Volatility Indicators

    /// <summary>ATR (Average True Range) — Wilder-style volatility. Period default 14.</summary>
    public static decimal CalculateATR(List<Models.Kline> klines, int period = 14)
    {
        if (klines == null || klines.Count < period + 1) return 0;
        int n = klines.Count;
        decimal sum = 0;
        for (int i = 1; i < period + 1; i++)
        {
            decimal h = klines[i].High, l = klines[i].Low, pc = klines[i - 1].Close;
            sum += Math.Max(h - l, Math.Max(Math.Abs(h - pc), Math.Abs(l - pc)));
        }
        decimal atr = sum / period;
        for (int i = period + 1; i < n; i++)
        {
            decimal h = klines[i].High, l = klines[i].Low, pc = klines[i - 1].Close;
            decimal tr = Math.Max(h - l, Math.Max(Math.Abs(h - pc), Math.Abs(l - pc)));
            atr = (atr * (period - 1) + tr) / period;
        }
        return SafeRound(atr, 4);
    }

    /// <summary>Z-Score (standard-deviation based outlier measure).</summary>
    public static decimal CalculateZScore(List<decimal> values)
    {
        if (values == null || values.Count < 20) return 0;
        int n = values.Count;
        int start = n - 20;
        decimal sum = 0;
        for (int i = start; i < n; i++) sum += values[i];
        decimal avg = sum / 20;
        decimal sumSq = 0;
        for (int i = start; i < n; i++) { decimal d = values[i] - avg; sumSq += d * d; }
        decimal stdDev = (decimal)Math.Sqrt((double)(sumSq / 20));
        if (stdDev == 0) return 0;
        return SafeRound(SafeDivide(values[n - 1] - avg, stdDev, 0), 2);
    }

    /// <summary>Percentage volatility (stdDev / average * 100) over period.</summary>
    public static decimal CalculateVolatilityPercent(List<decimal> prices, int period)
    {
        if (prices == null || period <= 0) return 0;
        int n = prices.Count;
        if (n < period) return 0;
        int start = n - period;
        decimal sum = 0;
        for (int i = start; i < n; i++) sum += prices[i];
        decimal avg = sum / period;
        if (avg == 0) return 0;
        decimal sumSq = 0;
        for (int i = start; i < n; i++) { decimal d = prices[i] - avg; sumSq += d * d; }
        decimal stdDev = (decimal)Math.Sqrt((double)SafeDivide(sumSq, period, 0));
        return SafeRound(SafeDivide(stdDev * 100, avg, 0), 2);
    }

    #endregion

    #region Volume Indicators

    /// <summary>OBV (On-Balance Volume).</summary>
    public static decimal CalculateOBV(List<Models.Kline> klines)
    {
        if (klines == null || klines.Count < 2) return 0;
        decimal obv = 0;
        for (int i = 1; i < klines.Count; i++)
        {
            if (klines[i].Close > klines[i - 1].Close)
                obv += klines[i].Volume;
            else if (klines[i].Close < klines[i - 1].Close)
                obv -= klines[i].Volume;
        }
        return SafeRound(obv, 0);
    }

    /// <summary>VWAP (Volume Weighted Average Price) — typical price * volume weighted.</summary>
    public static decimal CalculateVWAP(List<Models.Kline> klines)
    {
        if (klines == null || klines.Count == 0) return 0;
        decimal totalPv = 0, totalV = 0;
        for (int i = 0; i < klines.Count; i++)
        {
            decimal tp = (klines[i].High + klines[i].Low + klines[i].Close) / 3;
            totalPv += tp * klines[i].Volume;
            totalV += klines[i].Volume;
        }
        return totalV == 0 ? 0 : SafeRound(SafeDivide(totalPv, totalV, 0), 2);
    }

    #endregion

    #region Statistical Helpers

    /// <summary>Median of values. Does not mutate input.</summary>
    public static decimal CalculateMedian(List<decimal> values)
    {
        if (values == null || values.Count == 0) return 0;
        var sorted = CopyForRead(values);
        sorted.Sort();
        int mid = sorted.Count / 2;
        return sorted.Count % 2 != 0 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    /// <summary>MAD (Median Absolute Deviation).</summary>
    public static decimal CalculateMAD(List<decimal> values)
    {
        if (values == null || values.Count == 0) return 0;
        decimal median = CalculateMedian(values);
        var devs = new List<decimal>(values.Count);
        for (int i = 0; i < values.Count; i++) devs.Add(Math.Abs(values[i] - median));
        return CalculateMedian(devs);
    }

    /// <summary>Robust Z-Score (median and MAD).</summary>
    public static decimal CalculateRobustZScore(List<decimal> values)
    {
        if (values == null || values.Count < 10) return 0;
        int n = values.Count;
        int start = n - 20;
        if (start < 0) start = 0;
        int len = n - start;
        var window = new List<decimal>(len);
        for (int i = start; i < n; i++) window.Add(values[i]);
        decimal median = CalculateMedian(window);
        decimal mad = CalculateMAD(window);
        if (mad == 0) return 0;
        return SafeRound(0.6745m * (values[n - 1] - median) / mad, 2);
    }

    /// <summary>R² (coefficient of determination) 0–1 for last 10 points.</summary>
    public static decimal CalculateR2(List<decimal> values)
    {
        if (values == null || values.Count < 10) return 0;
        int n = Math.Min(10, values.Count);
        int start = values.Count - n;
        decimal sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
        for (int x = 0; x < n; x++)
        {
            decimal y = values[start + x];
            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumX2 += (decimal)x * x;
        }
        decimal denom = n * sumX2 - sumX * sumX;
        if (Math.Abs(denom) < Epsilon) return 0;
        decimal slope = (n * sumXY - sumX * sumY) / denom;
        decimal intercept = (sumY - slope * sumX) / n;
        decimal yMean = sumY / n;
        decimal ssRes = 0, ssTot = 0;
        for (int x = 0; x < n; x++)
        {
            decimal yVal = values[start + x];
            decimal pred = slope * x + intercept;
            ssRes += (yVal - pred) * (yVal - pred);
            ssTot += (yVal - yMean) * (yVal - yMean);
        }
        if (ssTot == 0) return 0;
        return SafeRound(1 - SafeDivide(ssRes, ssTot, 0), 4);
    }

    /// <summary>Durbin-Watson (autocorrelation; 2 is ideal).</summary>
    public static decimal CalculateDurbinWatson(List<decimal> values)
    {
        if (values == null || values.Count < 10) return 2;
        int n = values.Count;
        var residuals = new List<decimal>(n - 1);
        for (int i = 1; i < n; i++) residuals.Add(values[i] - values[i - 1]);
        decimal num = 0, denom = 0;
        for (int i = 1; i < residuals.Count; i++)
            num += (residuals[i] - residuals[i - 1]) * (residuals[i] - residuals[i - 1]);
        for (int i = 0; i < residuals.Count; i++)
            denom += residuals[i] * residuals[i];
        if (denom == 0) return 2;
        return SafeRound(SafeDivide(num, denom, 2), 2);
    }

    /// <summary>Kelly Criterion — optimal fraction from win probability and win/loss ratio.</summary>
    public static decimal CalculateKelly(decimal winProb, decimal winLossRatio)
    {
        if (winLossRatio <= 0) return 0;
        decimal p = Math.Clamp(winProb, 0, 1);
        decimal q = 1 - p;
        decimal b = winLossRatio;
        decimal f = SafeDivide(b * p - q, b, 0);
        return Math.Clamp(f, 0, 1);
    }

    /// <summary>Optimal f (fraction of Kelly for risk management).</summary>
    public static decimal CalculateOptimalF(decimal kelly)
    {
        return SafeRound(Math.Clamp(kelly * 0.25m, 0, 1), 4);
    }

    /// <summary>Fibonacci retracement levels from price range.</summary>
    public static Dictionary<string, decimal> CalculateFibonacci(List<decimal> prices)
    {
        if (prices == null || prices.Count < 50) return new Dictionary<string, decimal>();
        decimal high = prices[0], low = prices[0];
        for (int i = 1; i < prices.Count; i++)
        {
            if (prices[i] > high) high = prices[i];
            if (prices[i] < low) low = prices[i];
        }
        decimal diff = high - low;
        return new Dictionary<string, decimal>
        {
            { "0.0", high },
            { "23.6", high - diff * 0.236m },
            { "38.2", high - diff * 0.382m },
            { "50.0", high - diff * 0.500m },
            { "61.8", high - diff * 0.618m },
            { "78.6", high - diff * 0.786m },
            { "100.0", low }
        };
    }

    #endregion

    #region Pattern & Structure

    /// <summary>Candlestick pattern detection (Hammer, ShootingStar, Doji, Engulfing, MorningStar).</summary>
    public static List<string> DetectPatterns(List<Models.Kline> klines)
    {
        var patterns = new List<string>();
        if (klines == null || klines.Count < 3) return patterns;
        int n = klines.Count;
        var current = klines[n - 1];
        var prev = klines[n - 2];
        var prev2 = klines[n - 3];
        decimal body = Math.Abs(current.Open - current.Close);
        decimal range = current.High - current.Low;
        if (range == 0) return patterns;
        decimal upperShadow = current.High - Math.Max(current.Open, current.Close);
        decimal lowerShadow = Math.Min(current.Open, current.Close) - current.Low;

        if (lowerShadow >= 2 * body && upperShadow <= 0.1m * body) patterns.Add("Hammer");
        if (upperShadow >= 2 * body && lowerShadow <= 0.1m * body) patterns.Add("ShootingStar");
        if (body <= 0.1m * range) patterns.Add("Doji");
        if (current.Close > current.Open && prev.Close < prev.Open && current.Open < prev.Close && current.Close > prev.Open)
            patterns.Add("BullishEngulfing");
        else if (current.Close < current.Open && prev.Close > prev.Open && current.Open > prev.Close && current.Close < prev.Open)
            patterns.Add("BearishEngulfing");
        if (prev2.Close < prev2.Open && body < 0.2m * Math.Abs(prev2.Open - prev2.Close) && current.Close > current.Open && current.Close > (prev2.Open + prev2.Close) / 2)
            patterns.Add("MorningStar");
        return patterns;
    }

    /// <summary>SMC — BOS/CHoCH (Break of Structure / Change of Character).</summary>
    public static (string type, decimal price, bool isStructureShift) DetectSMC(List<Models.Kline> klines)
    {
        if (klines == null || klines.Count < 20) return ("NONE", 0, false);
        int n = klines.Count;
        int start = n - 20;
        decimal lastHigh = 0, lastLow = decimal.MaxValue;
        for (int i = start + 1; i < n - 1; i++)
        {
            if (klines[i].High > klines[i - 1].High && klines[i].High > klines[i + 1].High)
                lastHigh = klines[i].High;
            if (klines[i].Low < klines[i - 1].Low && klines[i].Low < klines[i + 1].Low)
                lastLow = klines[i].Low;
        }
        var current = klines[n - 1];
        if (current.Close > lastHigh && lastHigh > 0) return ("BOS_BULLISH", lastHigh, true);
        if (current.Close < lastLow && lastLow < decimal.MaxValue) return ("BOS_BEARISH", lastLow, true);
        return ("NONE", 0, false);
    }

    /// <summary>FVG (Fair Value Gap) detection.</summary>
    public static List<(decimal top, decimal bottom, bool isBullish)> DetectFVG(List<Models.Kline> klines)
    {
        var gaps = new List<(decimal top, decimal bottom, bool isBullish)>();
        if (klines == null || klines.Count < 3) return gaps;
        int n = klines.Count;
        int scanStart = Math.Max(0, n - 10);
        for (int i = scanStart + 2; i < n; i++)
        {
            var p2 = klines[i - 2];
            var p0 = klines[i];
            if (p0.Low > p2.High) gaps.Add((p0.Low, p2.High, true));
            else if (p0.High < p2.Low) gaps.Add((p2.Low, p0.High, false));
        }
        return gaps;
    }

    /// <summary>Order Block level (last strong move candle).</summary>
    public static decimal DetectOrderBlock(List<Models.Kline> klines, bool isBullish)
    {
        if (klines == null || klines.Count < 5) return 0;
        int n = klines.Count;
        var last = klines[n - 1];
        var prev = klines[n - 2];
        decimal prevRange = Math.Abs(prev.Close - prev.Open);
        if (prevRange == 0) return 0;
        if (isBullish && last.Close > last.Open && (last.High - last.Low) > 2 * prevRange)
            return prev.Low;
        if (!isBullish && last.Close < last.Open && (last.High - last.Low) > 2 * prevRange)
            return prev.High;
        return 0;
    }

    #endregion
}
