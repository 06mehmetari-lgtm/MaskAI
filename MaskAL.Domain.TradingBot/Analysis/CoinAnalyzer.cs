using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot;

namespace MaskAL.Domain.TradingBot.Analysis;

/// <summary>
/// Global institutional-grade AI + Quant analysis engine for a single symbol.
/// Produces explainable scoring, SMC/FVG confirmation, multi-timeframe ensemble, regime-aware risk guidance.
/// </summary>
/// <remarks>
/// FAZ 4 (rapor B.2, C.4, C.5): SL/TP k1≥1.8, k2/k1≥1.5; Whale/Sentiment placeholder.
/// Phases 3, 4, 9, 10 depend on this analyzer; public API and output contract are preserved.
/// </remarks>
public class CoinAnalyzer
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly ILogger<CoinAnalyzer> _logger;

    public CoinAnalyzer(IBinanceRestClient binanceClient, ILogger<CoinAnalyzer> logger)
    {
        _binanceClient = binanceClient;
        _logger = logger;
    }

    /// <summary>
    /// Runs full multi-layer analysis: data fetch, indicators, SMC/FVG, regime, quantum score, rationale.
    /// Returns null on insufficient data or exception.
    /// </summary>
    public async Task<CoinAnalysis?> AnalyzeAsync(string symbol)
    {
        try
        {
            var (ticker, k1m, k5m, k1h, k4h, depth) = await FetchDataAsync(symbol).ConfigureAwait(false);
            if (ticker == null || k1m == null || k5m == null || k1h == null || k4h == null || depth == null)
                return null;
            if (k1m.Count < 50 || k5m.Count < 50 || k1h.Count < 50 || k4h.Count < 20)
                return null;

            decimal buyDepth = depth.Bids.Sum(b => b.Quantity);
            decimal sellDepth = depth.Asks.Sum(a => a.Quantity);
            decimal imbalance = (buyDepth + sellDepth) > 0 ? (buyDepth - sellDepth) / (buyDepth + sellDepth) : 0;

            var analysis = new CoinAnalysis
            {
                Symbol = symbol,
                CurrentPrice = ticker.LastPrice,
                Change24h = ticker.PriceChangePercent,
                Volume24h = ticker.QuoteVolume,
                BuyDepth = buyDepth,
                SellDepth = sellDepth,
                OrderbookImbalance = Math.Round(imbalance, 4),
                PassesFilters = false
            };

            var indicators = CalculateIndicators(k1h, k4h, analysis.CurrentPrice);
            ApplyIndicatorsToAnalysis(analysis, indicators, k1h, k4h);

            analysis.Score1m = CalculateSubScore(k1m, imbalance);
            analysis.Score5m = CalculateSubScore(k5m, imbalance);
            analysis.Score1h = CalculateSubScore(k1h, imbalance);
            analysis.Score4h = CalculateSubScore(k4h, imbalance);

            decimal rawScore = ComputeMultiTimeframeScore(analysis.Score1m, analysis.Score5m, analysis.Score1h, analysis.Score4h);
            string regime = DetectRegime(k1h, indicators.Atr, indicators.BbWidth, imbalance, ticker.QuoteVolume);
            var (smcType, smcPrice, isShift) = DetectSMC(k1h);
            var fvgList = DetectFVG(k1h);
            decimal volatilityPenalty = ComputeVolatilityPenalty(indicators.nATR);
            decimal liquidityPenalty = ComputeLiquidityPenalty(ticker.QuoteVolume, depth);
            decimal momentumStrength = Math.Clamp(Math.Abs(indicators.Slope1h) * indicators.R2_1h, 0m, 1m);
            bool isPump = DetectPumpTrap(k1h, analysis.ZScore, indicators.RVol);
            bool isDump = DetectDumpTrap(k1h, analysis.ZScore);

            analysis.IsPumpDetected = isPump;
            analysis.IsDumpDetected = isDump;
            analysis.Score = rawScore;
            analysis.ConfidenceScore = Math.Round(Math.Abs(indicators.Slope1h) * indicators.R2_1h, 4);

            analysis.AuditLog += $" | SMC: {smcType} @ {smcPrice}";
            if (fvgList.Any()) analysis.AuditLog += $" | FVG Found: {fvgList.Count}";

            analysis.HasBOS = smcType.Contains("BOS", StringComparison.OrdinalIgnoreCase);
            analysis.HasCHoCH = smcType.Contains("CHoCH", StringComparison.OrdinalIgnoreCase);
            analysis.HasFVG = fvgList.Count > 0;
            analysis.FVGStrength = fvgList.Count > 0 ? Math.Min(1m, fvgList.Count / 10m) : 0m;
            analysis.HasOrderBlock = TechnicalIndicators.DetectOrderBlock(k1h, true) > 0 || TechnicalIndicators.DetectOrderBlock(k1h, false) > 0;

            ApplySlTpAndRisk(analysis, indicators, k1h);
            ApplyInstitutionalIndicators(analysis, k1h, k4h, indicators);
            analysis.InstitutionalRating = CalculateRating(analysis, smcType);
            ApplyRecommendedQuantity(analysis);
            ApplyExecutionType(analysis, depth);
            ApplyDepthMetrics(analysis, depth);
            rawScore = ApplyRegimeAndPenalties(rawScore, regime, volatilityPenalty, liquidityPenalty, isPump, isDump);
            analysis.Score = Math.Round(Math.Clamp(rawScore, 0m, 100m), 2);
            analysis.RegimeType = regime;

            ApplyTrailingAndLadder(analysis, indicators.Atr);
            analysis.WhaleTransfers = TradingBotConstants.WhaleTransfersPlaceholder;
            analysis.SentimentScore = TradingBotConstants.SentimentScorePlaceholder;

            if (analysis.Score > 80)
            {
                analysis.IsShadowTradeActive = true;
                analysis.ShadowEntryPrice = analysis.CurrentPrice;
                analysis.ShadowPnL = 0;
            }

            BuildRationale(analysis, indicators.R2_1h, imbalance, k1h, regime, volatilityPenalty, liquidityPenalty, momentumStrength, smcType, fvgList.Count);
            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Quantum Multi-Layer Analyzer Error {Symbol}", symbol);
            return null;
        }
    }

    #region Data fetch

    private async Task<(Ticker? ticker, List<Kline>? k1m, List<Kline>? k5m, List<Kline>? k1h, List<Kline>? k4h, OrderBook? depth)> FetchDataAsync(string symbol)
    {
        var tickerTask = _binanceClient.Get24hTickerAsync(symbol);
        var k1mTask = _binanceClient.GetKlinesAsync(symbol, "1m", 100);
        var k5mTask = _binanceClient.GetKlinesAsync(symbol, "5m", 100);
        var k1hTask = _binanceClient.GetKlinesAsync(symbol, "1h", 200);
        var k4hTask = _binanceClient.GetKlinesAsync(symbol, "4h", 100);
        var depthTask = _binanceClient.GetOrderBookAsync(symbol, 20);
        await Task.WhenAll(tickerTask, k1mTask, k5mTask, k1hTask, k4hTask, depthTask).ConfigureAwait(false);
        return (await tickerTask.ConfigureAwait(false), await k1mTask.ConfigureAwait(false), await k5mTask.ConfigureAwait(false),
            await k1hTask.ConfigureAwait(false), await k4hTask.ConfigureAwait(false), await depthTask.ConfigureAwait(false));
    }

    #endregion

    #region CalculateIndicators (cached per run)

    private struct IndicatorCache
    {
        internal decimal Atr;
        internal decimal nATR;
        internal decimal BbWidth;
        internal decimal Slope1h;
        internal decimal R2_1h;
        internal decimal RVol;
        internal List<decimal> Closes1h;
    }

    /// <summary>Computes and caches ATR, Bollinger width, regression slope/R², and volume ratio for 1h.</summary>
    private static IndicatorCache CalculateIndicators(List<Kline> k1h, List<Kline> k4h, decimal currentPrice)
    {
        var closes1h = k1h.Select(k => k.Close).ToList();
        var kalman = new KalmanFilter(q: 0.0001m, r: 0.01m);
        var smoothedCloses = closes1h.Select(p => kalman.Update(p)).ToList();

        decimal atr = TechnicalIndicators.CalculateATR(k1h);
        decimal nATR = currentPrice > 0 ? (atr / currentPrice) * 100 : 0;
        var (upper, middle, lower) = TechnicalIndicators.CalculateBollingerBands(closes1h);
        decimal bbWidth = middle > 0 ? (upper - lower) / middle : 0;
        decimal slope1h = TechnicalIndicators.CalculateRegressionSlope(smoothedCloses);
        decimal r2_1h = TechnicalIndicators.CalculateR2(smoothedCloses);

        decimal recentVol = k1h.Count >= 5 ? k1h.TakeLast(5).Average(k => k.Volume) : 0;
        decimal avgVol = k1h.Count >= 20 ? k1h.TakeLast(20).Average(k => k.Volume) : 0;
        decimal rvol = avgVol > 0 ? recentVol / avgVol : 0;

        return new IndicatorCache
        {
            Atr = atr,
            nATR = nATR,
            BbWidth = bbWidth,
            Slope1h = slope1h,
            R2_1h = r2_1h,
            RVol = rvol,
            Closes1h = closes1h
        };
    }

    private static void ApplyIndicatorsToAnalysis(CoinAnalysis analysis, IndicatorCache ind, List<Kline> k1h, List<Kline> k4h)
    {
        analysis.ZScore = TechnicalIndicators.CalculateRobustZScore(ind.Closes1h);
        analysis.RegressionSlope = ind.Slope1h;
        analysis.R2 = ind.R2_1h;
        analysis.TrendDirection = ind.Slope1h > 0 ? "UP" : (ind.Slope1h < 0 ? "DOWN" : "NEUTRAL");
        analysis.ATR = ind.Atr;
        analysis.nATR = ind.nATR;
        if (ind.BbWidth < TradingBotConstants.BbWidthLowVolThreshold)
            analysis.IsLowVolatilitySignal = true;
    }

    #endregion

    #region Multi-timeframe score (higher TF dominates)

    /// <summary>Weighted geometric mean: 4h and 1h have higher weight for institutional alignment.</summary>
    private static decimal ComputeMultiTimeframeScore(decimal s1m, decimal s5m, decimal s1h, decimal s4h)
    {
        double w1m = 0.15;
        double w5m = 0.20;
        double w1h = 0.30;
        double w4h = 0.35;
        double v1m = Math.Max(0.01, (double)Math.Max(1, s1m));
        double v5m = Math.Max(0.01, (double)Math.Max(1, s5m));
        double v1h = Math.Max(0.01, (double)Math.Max(1, s1h));
        double v4h = Math.Max(0.01, (double)Math.Max(1, s4h));
        double product = Math.Pow(v1m, w1m) * Math.Pow(v5m, w5m) * Math.Pow(v1h, w1h) * Math.Pow(v4h, w4h);
        return (decimal)product;
    }

    #endregion

    #region DetectRegime

    /// <summary>Classifies market regime: Trend, Range, HighVolatility, LowLiquidity for score adaptation.</summary>
    private static string DetectRegime(List<Kline> k1h, decimal atr, decimal bbWidth, decimal imbalance, decimal volume24h)
    {
        if (volume24h < 500_000m) return "LowLiquidity";
        if (bbWidth > TradingBotConstants.BbWidthHighVolThreshold || (atr > 0 && k1h.Any() && atr / k1h.Last().Close > 0.05m))
            return "HighVolatility";
        var closes = k1h.Select(k => k.Close).ToList();
        decimal slope = TechnicalIndicators.CalculateRegressionSlope(closes);
        decimal r2 = TechnicalIndicators.CalculateR2(closes);
        if (r2 > 0.6m && Math.Abs(slope) > 0.0001m) return "Trend";
        return "Range";
    }

    #endregion

    #region DetectSMC (BOS/CHoCH confirmation)

    /// <summary>Delegates to TechnicalIndicators; BOS confirms trend continuation, CHoCH reversal.</summary>
    private static (string type, decimal price, bool isStructureShift) DetectSMC(List<Kline> klines)
    {
        return TechnicalIndicators.DetectSMC(klines);
    }

    #endregion

    #region DetectFVG (imbalance strength)

    /// <summary>FVG detection with minimum imbalance strength; returns only valid gaps.</summary>
    private static List<(decimal top, decimal bottom, bool isBullish)> DetectFVG(List<Kline> klines)
    {
        var gaps = TechnicalIndicators.DetectFVG(klines);
        decimal minImbalance = 0.001m;
        return gaps.Where(g =>
        {
            decimal size = Math.Abs(g.top - g.bottom);
            decimal threshold = klines.Last().Close * minImbalance;
            return size >= threshold;
        }).ToList();
    }

    #endregion

    #region Penalties and traps

    private static decimal ComputeVolatilityPenalty(decimal nATR)
    {
        if (nATR <= 0) return 0m;
        if (nATR > 8m) return 0.25m;
        if (nATR > 5m) return 0.10m;
        return 0m;
    }

    private static decimal ComputeLiquidityPenalty(decimal volume24h, OrderBook depth)
    {
        decimal bidAsk = depth.Bids.Sum(b => b.Quantity) + depth.Asks.Sum(a => a.Quantity);
        if (volume24h < 1_000_000m || bidAsk < 10_000m) return 0.15m;
        if (volume24h < 2_000_000m) return 0.05m;
        return 0m;
    }

    private static bool DetectPumpTrap(List<Kline> k1h, decimal zScore, decimal rvol)
    {
        if (k1h.Count < 10) return false;
        var last = k1h.Last();
        decimal body = Math.Abs(last.Close - last.Open);
        decimal range = last.High - last.Low;
        bool bigCandle = range > 0 && body / range > 0.6m;
        bool overbought = zScore > 2.0m;
        bool volumeSpike = rvol > 2.5m;
        return bigCandle && (overbought || volumeSpike);
    }

    private static bool DetectDumpTrap(List<Kline> k1h, decimal zScore)
    {
        if (k1h.Count < 5) return false;
        var last = k1h.Last();
        bool bearCandle = last.Close < last.Open;
        decimal range = last.High - last.Low;
        bool bigDown = range > 0 && (last.Open - last.Close) / range > 0.6m;
        return bearCandle && bigDown && zScore < -2.0m;
    }

    private static decimal ApplyRegimeAndPenalties(decimal rawScore, string regime, decimal volPenalty, decimal liqPenalty, bool isPump, bool isDump)
    {
        if (isPump || isDump) rawScore -= 15m;
        rawScore -= (volPenalty + liqPenalty) * 100m;
        if (regime == "LowLiquidity") rawScore -= 10m;
        if (regime == "HighVolatility") rawScore -= 5m;
        return rawScore;
    }

    #endregion

    #region SL/TP and risk application

    private static void ApplySlTpAndRisk(CoinAnalysis analysis, IndicatorCache ind, List<Kline> k1h)
    {
        decimal k1 = TradingBotConstants.GetK1FromBbWidth(ind.BbWidth);
        decimal k2 = TradingBotConstants.GetK2FromBbWidth(ind.BbWidth);
        k2 = TradingBotConstants.ClampK2(k1, k2);

        if (ind.Atr > 0 && analysis.CurrentPrice > 0)
        {
            decimal sl = analysis.CurrentPrice - (k1 * ind.Atr);
            decimal tp = analysis.CurrentPrice + (k2 * ind.Atr);
            if (sl > 0 && tp > analysis.CurrentPrice)
            {
                analysis.StopLoss = Math.Round(sl, TradingBotConstants.PriceDecimalPlaces);
                analysis.TakeProfit = Math.Round(tp, TradingBotConstants.PriceDecimalPlaces);
            }
            else
            {
                analysis.StopLoss = 0;
                analysis.TakeProfit = 0;
            }
        }
        else
        {
            analysis.StopLoss = 0;
            analysis.TakeProfit = 0;
        }

        decimal riskPerUnit = Math.Abs(analysis.CurrentPrice - analysis.StopLoss);
        decimal rewardPerUnit = Math.Abs(analysis.TakeProfit - analysis.CurrentPrice);
        decimal payoffRatio = riskPerUnit > 0 ? rewardPerUnit / riskPerUnit : 0;
        decimal pWin = analysis.Score / 100.0m;
        decimal pLose = 1 - pWin;
        analysis.ExpectedValue = (pWin * rewardPerUnit) - (pLose * riskPerUnit);
        analysis.KellyFraction = TechnicalIndicators.CalculateKelly(pWin, payoffRatio);
        analysis.OptimalF = TechnicalIndicators.CalculateOptimalF(analysis.KellyFraction);
        analysis.DivergenceScore = CalculateDivergenceScore(k1h);
        analysis.DurbinWatson = TechnicalIndicators.CalculateDurbinWatson(ind.Closes1h);
    }

    #endregion

    #region Institutional indicators and rating

    private static void ApplyInstitutionalIndicators(CoinAnalysis analysis, List<Kline> k1h, List<Kline> k4h, IndicatorCache ind)
    {
        analysis.DetectedPatterns = TechnicalIndicators.DetectPatterns(k1h);
        var ichi1h = TechnicalIndicators.CalculateIchimoku(k1h);
        analysis.IsAboveCloud = k1h.Count >= 52 && analysis.CurrentPrice > Math.Max(ichi1h.senkouA, ichi1h.senkouB);
        analysis.ADX = TechnicalIndicators.CalculateADX(k1h, 14);
        if (k4h.Count >= 52)
        {
            var ichi4h = TechnicalIndicators.CalculateIchimoku(k4h);
            decimal close4h = k4h.Last().Close;
            analysis.IsAboveCloud4h = close4h > Math.Max(ichi4h.senkouA, ichi4h.senkouB);
        }
        else
            analysis.IsAboveCloud4h = false;

        var (p, s1, r1, s2, r2) = TechnicalIndicators.CalculatePivotPoints(k1h.Last());
        analysis.PivotPoint = p;
        analysis.Support1 = s1;
        analysis.Resistance1 = r1;
    }

    /// <summary>InstitutionalRating (AAA/AA/A/B/C). AAA requires BOS confirmation and safe volatility; rejects fake pumps.</summary>
    private static string CalculateRating(CoinAnalysis a, string smcType)
    {
        bool smcConfirmed = smcType.Contains("BOS_BULLISH", StringComparison.OrdinalIgnoreCase) || (a.AuditLog?.Contains("BOS_BULLISH") == true);
        decimal adx = a.ADX;
        bool volWithinBounds = a.nATR <= TradingBotConstants.nATRThresholdForReducedRisk * 2m && a.nATR > 0;
        bool notFakePump = !a.IsPumpDetected;

        if (a.Score >= TradingBotConstants.MinScoreAaa && a.R2 >= TradingBotConstants.MinR2Aaa && a.ExpectedValue > 0 && a.IsAboveCloud && smcConfirmed && volWithinBounds && notFakePump)
            return "AAA";
        if (adx >= TradingBotConstants.ADXMinForAa && a.IsAboveCloud4h && a.Score >= TradingBotConstants.MinScoreAa && a.R2 >= TradingBotConstants.MinR2Aa && a.ExpectedValue > 0)
            return "AA";
        if (a.Score >= TradingBotConstants.MinScoreA && a.R2 >= TradingBotConstants.MinR2A && a.ExpectedValue > 0) return "A";
        if (a.Score >= TradingBotConstants.MinScoreB) return "B";
        return "C";
    }

    private static void ApplyRecommendedQuantity(CoinAnalysis analysis)
    {
        decimal cashToRisk = TradingBotConstants.GetRiskPerTradeUsdtByNATR(analysis.nATR);
        analysis.EffectiveRiskPerTradeUsdt = cashToRisk;
        decimal riskPerUnit = Math.Abs(analysis.CurrentPrice - analysis.StopLoss);
        if (riskPerUnit > 0 && analysis.CurrentPrice > 0 && analysis.StopLoss > 0)
        {
            decimal qtyFromRisk = cashToRisk / riskPerUnit;
            decimal maxQtyBySize = TradingBotConstants.MaxPositionSizeUsdt / analysis.CurrentPrice;
            decimal quantity = Math.Max(0, Math.Min(qtyFromRisk, maxQtyBySize));
            analysis.RecommendedQuantity = Math.Round(quantity, TradingBotConstants.QuantityDecimalPlaces);
        }
        else
            analysis.RecommendedQuantity = 0;
    }

    private static void ApplyExecutionType(CoinAnalysis analysis, OrderBook depth)
    {
        if (depth.Asks.Any() && depth.Bids.Any())
        {
            decimal bestBid = depth.Bids.First().Price;
            decimal bestAsk = depth.Asks.First().Price;
            decimal spreadPercent = (bestAsk - bestBid) / ((bestBid + bestAsk) / 2) * 100;
            analysis.ExecutionType = spreadPercent <= 0.1m ? "MARKET" : "LIMIT";
            analysis.SuggestedEntryType = analysis.ExecutionType == "MARKET" ? "Market" : "OTE Ladder";
        }
        else
            analysis.SuggestedEntryType = "Market";
    }

    /// <summary>Plan 3.2: Derinlik metrikleri — spread bps, pressure, depth USDT (0.5%).</summary>
    private static void ApplyDepthMetrics(CoinAnalysis analysis, OrderBook depth)
    {
        if (depth == null || !depth.Bids.Any() || !depth.Asks.Any()) return;
        decimal bestBid = depth.Bids.First().Price;
        decimal bestAsk = depth.Asks.First().Price;
        decimal mid = (bestBid + bestAsk) / 2;
        if (mid <= 0) return;
        analysis.SpreadBps = Math.Round((bestAsk - bestBid) / mid * 10000m, 2);
        decimal bidVol = depth.Bids.Sum(b => b.Quantity);
        decimal askVol = depth.Asks.Sum(a => a.Quantity);
        decimal totalVol = bidVol + askVol;
        analysis.OrderBookPressure = totalVol > 0 ? Math.Round((bidVol - askVol) / totalVol, 4) : 0;
        decimal low = mid * 0.995m;
        decimal high = mid * 1.005m;
        decimal depthUsdt = depth.Bids.Where(b => b.Price >= low).Sum(b => b.Price * b.Quantity)
            + depth.Asks.Where(a => a.Price <= high).Sum(a => a.Price * a.Quantity);
        analysis.DepthUsdt05Pct = Math.Round(depthUsdt, 2);
    }

    private static void ApplyTrailingAndLadder(CoinAnalysis analysis, decimal atr)
    {
        analysis.BreakEvenStop = analysis.CurrentPrice + (0.2m * atr);
        analysis.TrailingStop = analysis.CurrentPrice - (1.5m * atr);
        analysis.ProfitLadder.Clear();
        for (int i = 1; i <= 5; i++)
            analysis.ProfitLadder.Add(analysis.CurrentPrice * (1 + (i * 0.01m)));
        if (analysis.CurrentPrice > 0)
        {
            analysis.LadderStagePrices = new List<decimal>
            {
                Math.Round(analysis.CurrentPrice * 0.995m, 8),
                Math.Round(analysis.CurrentPrice * 0.985m, 8)
            };
        }
    }

    #endregion

    #region CalculateQuantumScore (used inside flow via rawScore + penalties)

    // Score is computed inline: rawScore from ComputeMultiTimeframeScore, then ApplyRegimeAndPenalties.
    // Confidence = |Slope|*R2; risk/vol/liquidity/momentum are in AuditLog.

    #endregion

    #region BuildRationale (explainable output + risk guidance in audit)

    /// <summary>Builds rationale text and full audit JSON including regime, risk score, volatility/liquidity penalties, momentum, SL/TP guidance.</summary>
    private static void BuildRationale(CoinAnalysis a, decimal r2, decimal imbalance, List<Kline> klines, string regime,
        decimal volatilityPenalty, decimal liquidityPenalty, decimal momentumStrength, string smcType, int fvgCount)
    {
        var reasons = new List<string>();
        var audit = new List<string>();

        if (a.ZScore < -1.5m) { reasons.Add("İstatistiksel Dip Onayı"); audit.Add($"Z-Score ({a.ZScore:F2}) < -1.5: Mean-reversion olasılığı yüksek."); }
        if (r2 > 0.8m) { reasons.Add("Lineer Trend Güveni"); audit.Add($"R2 ({r2:F2}) > 0.8: Trend matematiksel olarak pürüzsüz."); }

        decimal recentVol = klines.Count >= 5 ? klines.TakeLast(5).Average(k => k.Volume) : 0;
        decimal avgVol = klines.Count >= 20 ? klines.TakeLast(20).Average(k => k.Volume) : 0;
        decimal rvol = avgVol > 0 ? recentVol / avgVol : 0;
        bool volumeConfirmed = klines.Count >= 20 && TradingBotConstants.PassesVolumeConfirm(recentVol, avgVol);
        bool multiTimeframeOk = TradingBotConstants.PassesMultiTimeframeScore(a.Score1h, a.Score4h, a.RegressionSlope);
        bool zScoreOk = TradingBotConstants.PassesZScoreForEntry(a.ZScore);
        if (rvol > 1.8m) { reasons.Add("Kurumsal Hacim Girişi"); audit.Add($"RVOL ({rvol:F2}) > 1.8: Anormal hacim artışı tespit edildi."); }

        if (a.Score4h > 75) { reasons.Add("Institutional 4h Trend Alignment"); audit.Add($"4h Score ({a.Score4h:F2}) > 75: Kurumsal zaman dilimi onayı."); }
        if (imbalance > 0.3m) { reasons.Add("Likidite Tersiyonu (Buy-Wall)"); audit.Add($"Imbalance ({imbalance:F2}) > 0.3: Alıcı baskısı tahtada baskın."); }
        else if (imbalance < -0.3m) { reasons.Add("Satıcı Baskısı (Sell-Wall)"); audit.Add($"Imbalance ({imbalance:F2}) < -0.3: Satış emirleri yoğunluğu."); }

        if (a.InstitutionalRating == "AAA") reasons.Add("INSTITUTIONAL AAA RATING");
        if (a.IsAboveCloud) reasons.Add("Kumo Breakout (Kuantum Geçişi)");
        if (a.DetectedPatterns.Any()) reasons.Add($"{a.DetectedPatterns.First()} Formasyonu");
        if (smcType.Contains("BOS_BULLISH", StringComparison.OrdinalIgnoreCase)) reasons.Add("Market Structure Shift (BOS)");
        if (fvgCount > 0) reasons.Add("Price Inefficiency (FVG)");
        if (a.Score > TradingBotConstants.MinScoreAaa) reasons.Add("Quantum Matrix Pattern");
        if (a.IsLowVolatilitySignal) reasons.Add("Düşük Volatilite Sıkışması");
        if (regime == "Trend") reasons.Add("Trend rejimi onayı");
        if (!reasons.Any()) reasons.Add("Stabil Piyasa Koşulları");

        a.Rationale = string.Join(" | ", reasons.Distinct().Take(5));
        a.RationaleSummary = a.Rationale.Length > 200 ? a.Rationale.Substring(0, 200) + "…" : a.Rationale;
        a.InstitutionalRationale = (a.HasBOS || a.HasFVG) ? "Kurumsal yapı onayı (BOS/FVG). " + a.RationaleSummary : a.RationaleSummary;

        decimal suggestedSlPct = a.CurrentPrice > 0 && a.StopLoss > 0 ? Math.Abs(a.CurrentPrice - a.StopLoss) / a.CurrentPrice * 100 : 0;
        decimal suggestedTpPct = a.CurrentPrice > 0 && a.TakeProfit > 0 ? Math.Abs(a.TakeProfit - a.CurrentPrice) / a.CurrentPrice * 100 : 0;
        decimal trailingActivationPct = TradingBotConstants.TrailingActivationPercent;

        a.AuditLog = System.Text.Json.JsonSerializer.Serialize(new
        {
            symbol = a.Symbol,
            score = a.Score,
            rawScore = a.Score,
            confidence = a.ConfidenceScore,
            riskScore = 1m - (volatilityPenalty + liquidityPenalty),
            volatilityPenalty = volatilityPenalty,
            liquidityPenalty = liquidityPenalty,
            momentumStrength = momentumStrength,
            regime = regime,
            smcType = smcType,
            fvgCount = fvgCount,
            suggestedSlPct = suggestedSlPct,
            suggestedTpPct = suggestedTpPct,
            trailingActivationPct = trailingActivationPct,
            metrics = new
            {
                zScore = a.ZScore,
                r2 = a.R2,
                rvol = rvol,
                imbalance = imbalance,
                whaleCount = a.WhaleTransfers,
                sentiment = a.SentimentScore,
                score4h = a.Score4h,
                ev = a.ExpectedValue,
                kelly = a.KellyFraction,
                divScore = a.DivergenceScore,
                dw = a.DurbinWatson,
                adx = a.ADX,
                isAboveCloud4h = a.IsAboveCloud4h,
                volumeConfirmed = volumeConfirmed,
                multiTimeframeOk = multiTimeframeOk,
                zScoreOk = zScoreOk,
                riskPerTradeUsdt = a.EffectiveRiskPerTradeUsdt,
                nATR = a.nATR
            },
            evidence = audit,
            timestamp = DateTime.UtcNow
        });

        a.PassesFilters = (a.InstitutionalRating == "AA" || a.InstitutionalRating == "AAA") && a.ExpectedValue > 0 && a.R2 >= TradingBotConstants.PassesFiltersMinR2
            && a.StopLoss > 0 && a.TakeProfit > 0
            && zScoreOk && volumeConfirmed && multiTimeframeOk;

        a.IsTradeable = a.PassesFilters;
        a.RejectReason = a.PassesFilters ? null : BuildRejectReason(a, zScoreOk, volumeConfirmed, multiTimeframeOk);

        decimal riskFromPenalties = (volatilityPenalty + liquidityPenalty) * 100m;
        a.RiskScore = Math.Round(Math.Clamp(riskFromPenalties, 0m, 100m), 2);
        a.VolatilityScore = a.nATR <= 0 ? 0 : Math.Round(Math.Clamp(a.nATR * 12.5m, 0m, 100m), 2);
        a.LiquidityScore = Math.Round(Math.Clamp(100m - liquidityPenalty * 200m, 0m, 100m), 2);
        a.TrendStrengthScore = Math.Round(Math.Clamp(a.ADX, 0m, 100m), 2);
    }

    private static string? BuildRejectReason(CoinAnalysis a, bool zScoreOk, bool volumeConfirmed, bool multiTimeframeOk)
    {
        if (a.InstitutionalRating != "AA" && a.InstitutionalRating != "AAA") return "Kurumsal derece AA/AAA değil.";
        if (a.ExpectedValue <= 0) return "Beklenen değer (EV) pozitif değil.";
        if (a.R2 < TradingBotConstants.PassesFiltersMinR2) return "R² yetersiz.";
        if (a.StopLoss <= 0 || a.TakeProfit <= 0) return "Stop/Target tanımlı değil.";
        if (!zScoreOk) return "Z-Score giriş bandında değil.";
        if (!volumeConfirmed) return "Hacim onayı yok.";
        if (!multiTimeframeOk) return "Çok zaman dilimi skoru yetersiz.";
        return "Filtreler geçilemedi.";
    }

    #endregion

    #region Sub-score and divergence (unchanged contract)

    private decimal CalculateSubScore(List<Kline> klines, decimal imbalance)
    {
        var closes = klines.Select(k => k.Close).ToList();
        decimal z = TechnicalIndicators.CalculateRobustZScore(closes);
        decimal zScoreNorm = Math.Clamp(1 - (Math.Abs(z) / 4.0m), 0, 1);
        var slope = TechnicalIndicators.CalculateRegressionSlope(closes);
        var r2 = TechnicalIndicators.CalculateR2(closes);
        decimal regScore = Math.Clamp(r2 * (slope > 0 ? 1.0m : 0.4m), 0, 1);
        var ema20 = TechnicalIndicators.CalculateEMA(closes, 20);
        var ema50 = TechnicalIndicators.CalculateEMA(closes, 50);
        decimal emaScore = (closes.Last() > ema20 && ema20 > ema50) ? 1.0m : (closes.Last() > ema20 ? 0.6m : 0.2m);
        var rsi = TechnicalIndicators.CalculateRSI(closes);
        decimal rsiScore = rsi < 30 ? 1.0m : (rsi > 70 ? 0.0m : (1 - Math.Abs(rsi - 50) / 50.0m));
        var recentVol = klines.TakeLast(3).Average(k => k.Volume);
        var avgVol = klines.Average(k => k.Volume);
        decimal volScore = Math.Clamp(avgVol > 0 ? recentVol / (avgVol * 2) : 0, 0, 1);
        decimal depthScore = Math.Clamp((imbalance + 1) / 2.0m, 0, 1);
        var ichi = TechnicalIndicators.CalculateIchimoku(klines);
        decimal ichiScore = (klines.Last().Close > ichi.senkouA && klines.Last().Close > ichi.senkouB) ? 1.0m :
            (klines.Last().Close > ichi.senkouA || klines.Last().Close > ichi.senkouB ? 0.5m : 0.0m);
        var pats = TechnicalIndicators.DetectPatterns(klines);
        decimal patScore = pats.Any(p => p.Contains("Bullish")) ? 1.0m : (pats.Contains("Doji") ? 0.5m : 0.2m);
        var smc = TechnicalIndicators.DetectSMC(klines);
        decimal smcScore = smc.type.Contains("BULLISH") ? 1.0m : (smc.type == "NONE" ? 0.4m : 0.0m);
        var gaps = TechnicalIndicators.DetectFVG(klines);
        decimal fvgScore = gaps.Any(g => g.isBullish) ? 1.0m : 0.4m;

        decimal score = (zScoreNorm * 0.15m) + (regScore * 0.10m) + (emaScore * 0.10m) + (rsiScore * 0.10m) +
            (volScore * 0.10m) + (depthScore * 0.10m) + (ichiScore * 0.10m) + (patScore * 0.10m) + (smcScore * 0.10m) + (fvgScore * 0.05m);
        return Math.Round(score * 100, 2);
    }

    private static decimal CalculateDivergenceScore(List<Kline> klines)
    {
        if (klines.Count < 20) return 0;
        var prices = klines.TakeLast(20).ToList();
        var closes = prices.Select(k => k.Close).ToList();
        decimal pLowOld = klines.Take(10).Min(k => k.Low);
        decimal pLowNew = klines.TakeLast(10).Min(k => k.Low);
        var rsiFull = TechnicalIndicators.CalculateRSI(closes, 14);
        var rsiOld = TechnicalIndicators.CalculateRSI(closes.Take(10).ToList(), 7);
        var rsiNew = TechnicalIndicators.CalculateRSI(closes.TakeLast(10).ToList(), 7);
        if (pLowNew < pLowOld && rsiNew > rsiOld)
        {
            decimal priceDiffRatio = Math.Abs((pLowNew - pLowOld) / (pLowOld != 0 ? pLowOld : 0.0001m));
            return priceDiffRatio * (rsiNew - rsiOld) * 100;
        }
        return 0;
    }

    #endregion
}
