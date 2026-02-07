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
    /// ADX (Average Directional Index) — Wilder smoothing ile trend gücü (0–100). FAZ 9 (F.4) AA/AAA kriteri.
    /// </summary>
    /// <remarks>+DM, -DM, TR Wilder smoothing; DX = 100*|+DI - -DI|/(+DI+-DI); ADX = smoothed DX.</remarks>
    public static decimal CalculateADX(List<Models.Kline> klines, int period = 14)
    {
        if (klines == null || klines.Count < period + 1) return 0;

        var plusDM = new List<decimal>();
        var minusDM = new List<decimal>();
        var tr = new List<decimal>();

        for (int i = 1; i < klines.Count; i++)
        {
            decimal highDiff = klines[i].High - klines[i - 1].High;
            decimal lowDiff = klines[i - 1].Low - klines[i].Low;
            plusDM.Add(highDiff > lowDiff && highDiff > 0 ? highDiff : 0);
            minusDM.Add(lowDiff > highDiff && lowDiff > 0 ? lowDiff : 0);

            decimal high = klines[i].High, low = klines[i].Low, prevClose = klines[i - 1].Close;
            tr.Add(Math.Max(high - low, Math.Max(Math.Abs(high - prevClose), Math.Abs(low - prevClose))));
        }

        decimal wilder = 1m / period;
        decimal smPlus = plusDM.Take(period).Sum();
        decimal smMinus = minusDM.Take(period).Sum();
        decimal smTR = tr.Take(period).Sum();
        if (smTR == 0) smTR = 0.0001m;

        decimal prevPlusDI = 100 * smPlus / smTR;
        decimal prevMinusDI = 100 * smMinus / smTR;
        decimal prevDX = Math.Abs(prevPlusDI - prevMinusDI) / (prevPlusDI + prevMinusDI > 0 ? prevPlusDI + prevMinusDI : 0.0001m) * 100;
        decimal adx = prevDX;

        for (int i = period; i < plusDM.Count; i++)
        {
            smPlus = smPlus - (smPlus * wilder) + plusDM[i];
            smMinus = smMinus - (smMinus * wilder) + minusDM[i];
            smTR = smTR - (smTR * wilder) + tr[i];
            if (smTR <= 0) smTR = 0.0001m;
            decimal plusDI = 100 * smPlus / smTR;
            decimal minusDI = 100 * smMinus / smTR;
            decimal dx = (plusDI + minusDI > 0) ? Math.Abs(plusDI - minusDI) / (plusDI + minusDI) * 100 : 0;
            adx = adx * (1 - wilder) + dx * wilder;
        }

        return Math.Round(Math.Min(100, Math.Max(0, adx)), 2);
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

    /// <summary>
    /// Z-Score (Standart Sapma Bazlı Aykırılık Tespiti)
    /// </summary>
    public static decimal CalculateZScore(List<decimal> values)
    {
        if (values.Count < 20) return 0;
        
        var recentValue = values.Last();
        var avg = values.TakeLast(20).Average();
        var sumOfSquares = values.TakeLast(20).Select(v => (v - avg) * (v - avg)).Sum();
        var stdDev = (decimal)Math.Sqrt((double)(sumOfSquares / 20));

        if (stdDev == 0) return 0;
        return Math.Round((recentValue - avg) / stdDev, 2);
    }

    /// <summary>
    /// Lineer Regresyon Eğimi (Trend Yönü ve Gücü)
    /// </summary>
    public static decimal CalculateRegressionSlope(List<decimal> values)
    {
        if (values.Count < 10) return 0;
        
        var y = values.TakeLast(10).ToList();
        int n = y.Count;
        decimal sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;

        for (int x = 0; x < n; x++)
        {
            sumX += x;
            sumY += y[x];
            sumXY += x * y[x];
            sumX2 += x * x;
        }

        decimal denominator = (n * sumX2 - sumX * sumX);
        if (denominator == 0) return 0;

        return Math.Round((n * sumXY - sumX * sumY) / denominator, 4);
    }

    /// <summary>
    /// Medyan Hesapla
    /// </summary>
    public static decimal CalculateMedian(List<decimal> values)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        int mid = sorted.Count / 2;
        return sorted.Count % 2 != 0 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    /// <summary>
    /// Median Absolute Deviation (MAD) - Standart sapmaya alternatif dayanıklı ölçüm
    /// </summary>
    public static decimal CalculateMAD(List<decimal> values)
    {
        if (values.Count == 0) return 0;
        var median = CalculateMedian(values);
        var deviations = values.Select(v => Math.Abs(v - median)).ToList();
        return CalculateMedian(deviations);
    }

    /// <summary>
    /// Robust Z-Score (Medyan ve MAD kullanarak aykırı değer tespiti)
    /// </summary>
    public static decimal CalculateRobustZScore(List<decimal> values)
    {
        if (values.Count < 10) return 0;
        var recent = values.Last();
        var median = CalculateMedian(values.TakeLast(20).ToList());
        var mad = CalculateMAD(values.TakeLast(20).ToList());

        if (mad == 0) return 0;
        // 0.6745 sabiti Mad'ı standart sapma ölçeğine yaklaştırır
        return Math.Round(0.6745m * (recent - median) / mad, 2);
    }

    /// <summary>
    /// R² (Belirlenim Katsayısı) - Regresyonun veriye ne kadar iyi uyduğunu ölçer (0-1 arası)
    /// </summary>
    public static decimal CalculateR2(List<decimal> values)
    {
        if (values.Count < 10) return 0;
        var y = values.TakeLast(10).ToList();
        int n = y.Count;
        
        decimal sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
        for (int x = 0; x < n; x++)
        {
            sumX += x;
            sumY += y[x];
            sumXY += x * y[x];
            sumX2 += x * x;
        }

        decimal denominator = (n * sumX2 - sumX * sumX);
        if (denominator == 0) return 0;

        decimal slope = (n * sumXY - sumX * sumY) / denominator;
        decimal intercept = (sumY - slope * sumX) / n;

        decimal ssRes = 0, ssTot = 0;
        decimal yMean = y.Average();

        for (int x = 0; x < n; x++)
        {
            decimal yPred = slope * x + intercept;
            ssRes += (y[x] - yPred) * (y[x] - yPred);
            ssTot += (y[x] - yMean) * (y[x] - yMean);
        }

        if (ssTot == 0) return 0;
        return Math.Round(1 - (ssRes / ssTot), 4);
    }

    /// <summary>
    /// Yüzdesel Volatilite (Standart Sapma / Ortalama * 100)
    /// </summary>
    public static decimal CalculateVolatilityPercent(List<decimal> prices, int period)
    {
        if (prices.Count < period) return 0;
        
        var recent = prices.TakeLast(period).ToList();
        var avg = recent.Average();
        if (avg == 0) return 0;

        var sumOfSquares = recent.Select(v => (v - avg) * (v - avg)).Sum();
        var stdDev = (decimal)Math.Sqrt((double)(sumOfSquares / period));

        return Math.Round((stdDev / avg) * 100, 2);
    }
    /// <summary>
    /// Durbin-Watson Testi (Otokorelasyon ölçer - 2.0 idealdir)
    /// </summary>
    public static decimal CalculateDurbinWatson(List<decimal> values)
    {
        if (values.Count < 10) return 2;
        
        decimal numerator = 0;
        decimal denominator = 0;
        
        // Artıkları (residuals) hesapla (Basitçe farklar üzerinden)
        var residuals = new List<decimal>();
        for (int i = 1; i < values.Count; i++) residuals.Add(values[i] - values[i - 1]);

        for (int i = 1; i < residuals.Count; i++)
        {
            numerator += (residuals[i] - residuals[i - 1]) * (residuals[i] - residuals[i - 1]);
        }
        
        denominator = residuals.Sum(r => r * r);
        
        if (denominator == 0) return 2;
        return Math.Round(numerator / denominator, 2);
    }

    /// <summary>
    /// Kelly Kriteri (Sermaye Oranı Hesaplama)
    /// f* = (p * b - q) / b
    /// p: Galibiyet olasılığı, b: Kar/Zarar oranı, q: Mağlubiyet olasılığı
    /// </summary>
    public static decimal CalculateKelly(decimal winProb, decimal winLossRatio)
    {
        if (winLossRatio <= 0) return 0;
        decimal p = Math.Clamp(winProb, 0, 1);
        decimal q = 1 - p;
        decimal b = winLossRatio;
        
        decimal f = (b * p - q) / b;
        return Math.Clamp(f, 0, 1);
    }

    /// <summary>
    /// Optimal f (Ralph Vince - Terminal Refah Maksimizasyonu)
    /// </summary>
    public static decimal CalculateOptimalF(decimal kelly)
    {
        // Profesyonel yönetimde Kelly'nin %20-30'u önerilir
        return Math.Round(kelly * 0.25m, 4);
    }

    /// <summary>
    /// Mahalanobis Uzaklığı (Multivariate Outlier Detection) - Basitleştirilmiş
    /// </summary>
    /// <summary>
    /// Ichimoku Cloud (Tenkan-sen, Kijun-sen, Senkou A, Senkou B, Chikou)
    /// </summary>
    public static (decimal tenkan, decimal kijun, decimal senkouA, decimal senkouB, decimal chikou) CalculateIchimoku(List<Models.Kline> klines)
    {
        if (klines.Count < 52) return (0, 0, 0, 0, 0);

        // Tenkan-sen (9-period: high+low / 2)
        var p9 = klines.TakeLast(9).ToList();
        decimal tenkan = (p9.Max(k => k.High) + p9.Min(k => k.Low)) / 2;

        // Kijun-sen (26-period: high+low / 2)
        var p26 = klines.TakeLast(26).ToList();
        decimal kijun = (p26.Max(k => k.High) + p26.Min(k => k.Low)) / 2;

        // Senkou Span A (Average of Tenkan and Kijun, plotted 26 periods ahead)
        decimal senkouA = (tenkan + kijun) / 2;

        // Senkou Span B (52-period: high+low / 2, plotted 26 periods ahead)
        var p52 = klines.TakeLast(52).ToList();
        decimal senkouB = (p52.Max(k => k.High) + p52.Min(k => k.Low)) / 2;

        // Chikou Span (Current close, plotted 26 periods behind)
        decimal chikou = klines.Last().Close;

        return (Math.Round(tenkan, 4), Math.Round(kijun, 4), Math.Round(senkouA, 4), Math.Round(senkouB, 4), Math.Round(chikou, 4));
    }

    /// <summary>
    /// Fibonacci Retracement Levels
    /// </summary>
    public static Dictionary<string, decimal> CalculateFibonacci(List<decimal> prices)
    {
        if (prices.Count < 50) return new Dictionary<string, decimal>();
        
        decimal high = prices.Max();
        decimal low = prices.Min();
        decimal diff = high - low;

        return new Dictionary<string, decimal>
        {
            { "0.0", high },
            { "23.6", high - (diff * 0.236m) },
            { "38.2", high - (diff * 0.382m) },
            { "50.0", high - (diff * 0.500m) },
            { "61.8", high - (diff * 0.618m) },
            { "78.6", high - (diff * 0.786m) },
            { "100.0", low }
        };
    }

    /// <summary>
    /// Pivot Points (Classic)
    /// </summary>
    public static (decimal P, decimal S1, decimal R1, decimal S2, decimal R2) CalculatePivotPoints(Models.Kline prevDay)
    {
        decimal p = (prevDay.High + prevDay.Low + prevDay.Close) / 3;
        decimal r1 = (2 * p) - prevDay.Low;
        decimal s1 = (2 * p) - prevDay.High;
        decimal r2 = p + (prevDay.High - prevDay.Low);
        decimal s2 = p - (prevDay.High - prevDay.Low);

        return (Math.Round(p, 4), Math.Round(s1, 4), Math.Round(r1, 4), Math.Round(s2, 4), Math.Round(r2, 4));
    }

    /// <summary>
    /// CCI (Commodity Channel Index)
    /// </summary>
    public static decimal CalculateCCI(List<Models.Kline> klines, int period = 20)
    {
        if (klines.Count < period) return 0;

        var tps = klines.TakeLast(period).Select(k => (k.High + k.Low + k.Close) / 3).ToList();
        decimal smaTp = tps.Average();
        decimal meanDeviation = tps.Select(tp => Math.Abs(tp - smaTp)).Average();

        if (meanDeviation == 0) return 0;
        decimal cci = (tps.Last() - smaTp) / (0.015m * meanDeviation);
        return Math.Round(cci, 2);
    }

    /// <summary>
    /// Mumluk Formasyon Motoru (Candlestick Pattern Engine)
    /// </summary>
    public static List<string> DetectPatterns(List<Models.Kline> klines)
    {
        var patterns = new List<string>();
        if (klines.Count < 3) return patterns;

        var current = klines.Last();
        var prev = klines[klines.Count - 2];
        var prev2 = klines[klines.Count - 3];

        decimal body = Math.Abs(current.Open - current.Close);
        decimal range = current.High - current.Low;
        if (range == 0) return patterns;

        decimal upperShadow = current.High - Math.Max(current.Open, current.Close);
        decimal lowerShadow = Math.Min(current.Open, current.Close) - current.Low;

        // 1. Hammer / Hanging Man
        if (lowerShadow >= 2 * body && upperShadow <= 0.1m * body)
        {
            patterns.Add("Hammer");
        }

        // 2. Shooting Star / Inverted Hammer
        if (upperShadow >= 2 * body && lowerShadow <= 0.1m * body)
        {
            patterns.Add("ShootingStar");
        }

        // 3. Doji
        if (body <= 0.1m * range)
        {
            patterns.Add("Doji");
        }

        // 4. Engulfing
        if (current.Close > current.Open && prev.Close < prev.Open && 
            current.Open < prev.Close && current.Close > prev.Open)
        {
            patterns.Add("BullishEngulfing");
        }
        else if (current.Close < current.Open && prev.Close > prev.Open && 
                 current.Open > prev.Close && current.Close < prev.Open)
        {
            patterns.Add("BearishEngulfing");
        }

        // 5. Morning Star
        if (prev2.Close < prev2.Open && body < 0.2m * Math.Abs(prev2.Open - prev2.Close) && current.Close > current.Open && current.Close > (prev2.Open + prev2.Close) / 2)
        {
            patterns.Add("MorningStar");
        }

        return patterns;
    }

    /// <summary>
    /// SMC (Smart Money Concepts) - BOS (Break of Structure) ve CHoCH (Change of Character) Tespiti
    /// </summary>
    public static (string type, decimal price, bool isStructureShift) DetectSMC(List<Models.Kline> klines)
    {
        if (klines.Count < 20) return ("NONE", 0, false);

        var recent = klines.TakeLast(20).ToList();
        var current = recent.Last();
        
        // Basit Swing High/Low tespiti (3-bar fractal)
        decimal lastHigh = 0;
        decimal lastLow = decimal.MaxValue;
        
        for (int i = 1; i < recent.Count - 1; i++)
        {
            if (recent[i].High > recent[i-1].High && recent[i].High > recent[i+1].High)
                lastHigh = recent[i].High;
            if (recent[i].Low < recent[i-1].Low && recent[i].Low < recent[i+1].Low)
                lastLow = recent[i].Low;
        }

        // BOS: Mevcut trendin devamını onaylayan kırılım
        if (current.Close > lastHigh && lastHigh > 0) 
            return ("BOS_BULLISH", lastHigh, true);
        if (current.Close < lastLow && lastLow < decimal.MaxValue) 
            return ("BOS_BEARISH", lastLow, true);

        // CHoCH: Trend yön değişiminin ilk sinyali
        // (Burada basitleştirilmiş bir mantık kullanıyoruz)
        return ("NONE", 0, false);
    }

    /// <summary>
    /// FVG (Fair Value Gap) - Piyasa Verimsizliği Tespiti
    /// </summary>
    public static List<(decimal top, decimal bottom, bool isBullish)> DetectFVG(List<Models.Kline> klines)
    {
        var gaps = new List<(decimal top, decimal bottom, bool isBullish)>();
        if (klines.Count < 3) return gaps;

        // Son 10 mumda FVG tara
        var scanRange = klines.TakeLast(10).ToList();

        for (int i = 2; i < scanRange.Count; i++)
        {
            var p2 = scanRange[i - 2];
            var p1 = scanRange[i - 1]; // Ortadaki mum (hızlı hareket)
            var p0 = scanRange[i];

            // Bullish FVG (Gap Up)
            if (p0.Low > p2.High)
            {
                gaps.Add((p0.Low, p2.High, true));
            }
            // Bearish FVG (Gap Down)
            else if (p0.High < p2.Low)
            {
                gaps.Add((p2.Low, p0.High, false));
            }
        }

        return gaps;
    }

    /// <summary>
    /// Order Block (Kurumsal Emir Bloğu) Tespiti
    /// </summary>
    public static decimal DetectOrderBlock(List<Models.Kline> klines, bool isBullish)
    {
        if (klines.Count < 5) return 0;
        
        // Bullish OB: Sert yükselişten önceki son düşüş mumu
        // Bearish OB: Sert düşüşten önceki son yükseliş mumu
        var last = klines.Last();
        var prev = klines[klines.Count - 2];
        
        if (isBullish && last.Close > last.Open && (last.High - last.Low) > 2 * Math.Abs(prev.Close - prev.Open))
            return prev.Low;
        
        if (!isBullish && last.Close < last.Open && (last.High - last.Low) > 2 * Math.Abs(prev.Close - prev.Open))
            return prev.High;

        return 0;
    }
}
