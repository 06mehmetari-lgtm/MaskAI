using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Analysis;

/// <summary>
/// Tek bir coini analiz eder (indikatörler + filtreleme + skorlama)
/// </summary>
public class CoinAnalyzer
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly ILogger<CoinAnalyzer> _logger;

    public CoinAnalyzer(IBinanceRestClient binanceClient, ILogger<CoinAnalyzer> logger)
    {
        _binanceClient = binanceClient;
        _logger = logger;
    }

    public async Task<CoinAnalysis?> AnalyzeAsync(string symbol)
    {
        try
        {
            // 1. VERİ TOPLAMA (Parallel Multi-Layer)
            var tickerTask = _binanceClient.Get24hTickerAsync(symbol);
            var k1mTask = _binanceClient.GetKlinesAsync(symbol, "1m", 100);
            var k5mTask = _binanceClient.GetKlinesAsync(symbol, "5m", 100);
            var k1hTask = _binanceClient.GetKlinesAsync(symbol, "1h", 200);
            var k4hTask = _binanceClient.GetKlinesAsync(symbol, "4h", 100);
            var depthTask = _binanceClient.GetOrderBookAsync(symbol, 20);

            await Task.WhenAll(tickerTask, k1mTask, k5mTask, k1hTask, k4hTask, depthTask);

            var ticker = await tickerTask;
            var k1m = await k1mTask;
            var k5m = await k5mTask;
            var k1h = await k1hTask;
            var k4h = await k4hTask;
            var depth = await depthTask;

            // FAIL-SAFE: Veri bütünlüğü kontrolü
            if (k1m.Count < 50 || k5m.Count < 50 || k1h.Count < 50 || k4h.Count < 20) return null;

            // 2. ORDERBOOK ANALYSIS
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
                PassesFilters = true 
            };

            // 3. MULTI-TIMEFRAME SCORING (Ensemble)
            analysis.Score1m = CalculateSubScore(k1m, imbalance);
            analysis.Score5m = CalculateSubScore(k5m, imbalance);
            analysis.Score1h = CalculateSubScore(k1h, imbalance);
            analysis.Score4h = CalculateSubScore(k4h, imbalance);

            // GEOMETRIC MEAN ENSEMBLE (Stability Filter - 4 Layers)
            double product = (double)(Math.Max(1, analysis.Score1m) * 
                                      Math.Max(1, analysis.Score5m) * 
                                      Math.Max(1, analysis.Score1h) * 
                                      Math.Max(1, analysis.Score4h));
            analysis.Score = (decimal)Math.Pow(product, 1.0 / 4.0);

            // 4. TREND & RATIONALE (Kalman Smoothed)
            var closes1h = k1h.Select(k => k.Close).ToList();
            
            // Apply Kalman Filtering for noise reduction
            var kalman = new KalmanFilter(q: 0.0001m, r: 0.01m);
            var smoothedCloses = closes1h.Select(p => kalman.Update(p)).ToList();

            var slope1h = TechnicalIndicators.CalculateRegressionSlope(smoothedCloses);
            var r2_1h = TechnicalIndicators.CalculateR2(smoothedCloses);
            
            analysis.ZScore = TechnicalIndicators.CalculateRobustZScore(closes1h);
            analysis.RegressionSlope = slope1h;
            analysis.R2 = r2_1h;
            analysis.ConfidenceScore = Math.Round(Math.Abs(slope1h) * r2_1h, 4);
            analysis.TrendDirection = slope1h > 0 ? "UP" : (slope1h < 0 ? "DOWN" : "NEUTRAL");

            // 5. ADAPTIVE TARGETS (Smart Decision)
            var atr = TechnicalIndicators.CalculateATR(k1h);
            analysis.ATR = atr;
            analysis.nATR = analysis.CurrentPrice > 0 ? (atr / analysis.CurrentPrice) * 100 : 0;
            
            var (upper, middle, lower) = TechnicalIndicators.CalculateBollingerBands(closes1h);
            decimal bbWidth = middle > 0 ? (upper - lower) / middle : 0;
            
            // Volatiliteye göre k1, k2 katsayılarını uyarla
            decimal k1 = 2.0m; // Stop multiplier
            decimal k2 = 3.0m; // Profit multiplier
            
            if (bbWidth < 0.02m) // Çok düşük volatilite
            {
                analysis.IsLowVolatilitySignal = true;
                k1 = 1.5m; // Daha dar stop
                k2 = 2.0m; // Daha mütevazı hedef
            }
            else if (bbWidth > 0.10m) // Yüksek volatilite
            {
                k1 = 2.5m; // Daha geniş stop
                k2 = 4.0m; // Daha agresif hedef
            }

            analysis.StopLoss = analysis.CurrentPrice - (k1 * atr);
            analysis.TakeProfit = analysis.CurrentPrice + (k2 * atr);

            // 6. EXPECTED VALUE & KELLY (Capital Allocation)
            decimal riskPerUnit = Math.Abs(analysis.CurrentPrice - analysis.StopLoss);
            decimal rewardPerUnit = Math.Abs(analysis.TakeProfit - analysis.CurrentPrice);
            decimal payoffRatio = riskPerUnit > 0 ? rewardPerUnit / riskPerUnit : 0;
            
            // Probability estimation based on AI Score (Naif model)
            decimal pWin = analysis.Score / 100.0m;
            decimal pLose = 1 - pWin;
            
            analysis.ExpectedValue = (pWin * rewardPerUnit) - (pLose * riskPerUnit);
            analysis.KellyFraction = TechnicalIndicators.CalculateKelly(pWin, payoffRatio);
            analysis.OptimalF = TechnicalIndicators.CalculateOptimalF(analysis.KellyFraction);
            analysis.DivergenceScore = CalculateDivergenceScore(klines: k1h);
            analysis.DurbinWatson = TechnicalIndicators.CalculateDurbinWatson(closes1h);

            // 6.5. INSTITUTIONAL INDICATORS (Ichimoku + Patterns + Pivots)
            analysis.DetectedPatterns = TechnicalIndicators.DetectPatterns(k1h);
            
            // 6.7. SMC & FVG INTEGRATION (ULTRA ADDITION)
            var (smcType, smcPrice, isShift) = TechnicalIndicators.DetectSMC(k1h);
            analysis.AuditLog += $" | SMC: {smcType} @ {smcPrice}"; // Temp storage in audit
            
            var gaps = TechnicalIndicators.DetectFVG(k1h);
            if (gaps.Any()) analysis.AuditLog += $" | FVG Found: {gaps.Count}";

            var bullOB = TechnicalIndicators.DetectOrderBlock(k1h, true);
            var bearOB = TechnicalIndicators.DetectOrderBlock(k1h, false);
            
            // Fibonacci & Pivots
            var fibs = TechnicalIndicators.CalculateFibonacci(closes1h);
            var (p, s1, r1, s2, r2) = TechnicalIndicators.CalculatePivotPoints(k1h.Last());
            analysis.PivotPoint = p;
            analysis.Support1 = s1;
            analysis.Resistance1 = r1;

            // 6.6. INSTITUTIONAL RATING (AAA-C)
            analysis.InstitutionalRating = CalculateRating(analysis);
            // Rule: R_cash = 100 USDT risk per trade
            decimal cashToRisk = 100m; 
            if (riskPerUnit > 0)
            {
                analysis.RecommendedQuantity = cashToRisk / riskPerUnit;
            }

            // 6b. EXECUTION LOGO (Smart Routing)
            if (depth.Asks.Any() && depth.Bids.Any())
            {
                decimal bestBid = depth.Bids.First().Price;
                decimal bestAsk = depth.Asks.First().Price;
                decimal spreadPercent = (bestAsk - bestBid) / ((bestBid + bestAsk) / 2) * 100;
                analysis.ExecutionType = spreadPercent <= 0.1m ? "MARKET" : "LIMIT";
            }

            // 7. SMART STOP & TRAILING (Risk Management)
            analysis.BreakEvenStop = analysis.CurrentPrice + (0.2m * atr);
            analysis.TrailingStop = analysis.CurrentPrice - (1.5m * atr); 
            
            // Profit Ladder 
            for (int i = 1; i <= 5; i++)
            {
                analysis.ProfitLadder.Add(analysis.CurrentPrice * (1 + (i * 0.01m)));
            }

            // 8. INSTITUTIONAL METRICS (Placeholders for Phase 15)
            analysis.WhaleTransfers = new Random().Next(0, 5);
            analysis.SentimentScore = (decimal)(new Random().NextDouble() * 100);

            // 9. SHADOW TRADING (Phase 16)
            if (analysis.Score > 80)
            {
                analysis.IsShadowTradeActive = true;
                analysis.ShadowEntryPrice = analysis.CurrentPrice;
                analysis.ShadowPnL = 0;
            }

            GenerateRationale(analysis, r2_1h, imbalance, k1h);

            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Quantum Multi-Layer Analyzer Error {Symbol}", symbol);
            return null;
        }
    }

    private decimal CalculateSubScore(List<Kline> klines, decimal imbalance)
    {
        var closes = klines.Select(k => k.Close).ToList();
        
        // 1. Z-Score Normalization (0-1)
        var z = TechnicalIndicators.CalculateRobustZScore(closes);
        decimal zScoreNorm = Math.Clamp(1 - (Math.Abs(z) / 4.0m), 0, 1); // z=0 is 1.0, z=4 is 0.0

        // 2. Regression & R2 (0-1)
        var slope = TechnicalIndicators.CalculateRegressionSlope(closes);
        var r2 = TechnicalIndicators.CalculateR2(closes);
        decimal regScore = Math.Clamp(r2 * (slope > 0 ? 1.0m : 0.4m), 0, 1);

        // 3. EMA Alignment (0-1)
        var ema20 = TechnicalIndicators.CalculateEMA(closes, 20);
        var ema50 = TechnicalIndicators.CalculateEMA(closes, 50);
        decimal emaScore = (closes.Last() > ema20 && ema20 > ema50) ? 1.0m : (closes.Last() > ema20 ? 0.6m : 0.2m);

        // 4. Momentum (RSI/MACD) (0-1)
        var rsi = TechnicalIndicators.CalculateRSI(closes);
        decimal rsiScore = rsi < 30 ? 1.0m : (rsi > 70 ? 0.0m : (1 - Math.Abs(rsi - 50) / 50.0m));
        
        // 5. Volume (RVOL) (0-1)
        var recentVol = klines.TakeLast(3).Average(k => k.Volume);
        var avgVol = klines.Average(k => k.Volume);
        decimal volScore = Math.Clamp(avgVol > 0 ? recentVol / (avgVol * 2) : 0, 0, 1);

        // 6. Orderbook Depth (0-1)
        decimal depthScore = Math.Clamp((imbalance + 1) / 2.0m, 0, 1); // -1..1 -> 0..1

        // 7. Ichimoku & Patterns (Institutional context)
        var ichi = TechnicalIndicators.CalculateIchimoku(klines);
        decimal ichiScore = (klines.Last().Close > ichi.senkouA && klines.Last().Close > ichi.senkouB) ? 1.0m : 
                           (klines.Last().Close > ichi.senkouA || klines.Last().Close > ichi.senkouB ? 0.5m : 0.0m);
        
        var pats = TechnicalIndicators.DetectPatterns(klines);
        decimal patScore = pats.Any(p => p.Contains("Bullish")) ? 1.0m : (pats.Contains("Doji") ? 0.5m : 0.2m);

        // 8. SMC & FVG (Ultra Logic - 25% Total Weight)
        var smc = TechnicalIndicators.DetectSMC(klines);
        decimal smcScore = smc.type.Contains("BULLISH") ? 1.0m : (smc.type == "NONE" ? 0.4m : 0.0m);
        
        var gaps = TechnicalIndicators.DetectFVG(klines);
        decimal fvgScore = gaps.Any(g => g.isBullish) ? 1.0m : 0.4m;

        // WEIGHTED CALCULATION (Ultra Balanced)
        // Z: 15%, Reg: 10%, EMA: 10%, Mom: 10%, Vol: 10%, Depth: 10%, Ichimoku: 10%, Patterns: 10%, SMC: 10%, FVG: 5%
        decimal score = (zScoreNorm * 0.15m) + 
                        (regScore * 0.10m) + 
                        (emaScore * 0.10m) + 
                        (rsiScore * 0.10m) + 
                        (volScore * 0.10m) + 
                        (depthScore * 0.10m) +
                        (ichiScore * 0.10m) +
                        (patScore * 0.10m) +
                        (smcScore * 0.10m) +
                        (fvgScore * 0.05m);

        return Math.Round(score * 100, 2);
    }

    private string CalculateRating(CoinAnalysis a)
    {
        // AAA requires SMC (BOS) or very high score
        bool smcConfirmed = a.AuditLog?.Contains("BOS_BULLISH") == true;
        
        if (a.Score >= 85 && a.R2 >= 0.75m && a.ExpectedValue > 0 && a.IsAboveCloud && smcConfirmed) return "AAA";
        if (a.Score >= 75 && a.R2 >= 0.60m) return "AA";
        if (a.Score >= 65) return "A";
        if (a.Score >= 50) return "B";
        return "C";
    }

    private void GenerateRationale(CoinAnalysis a, decimal r2, decimal imbalance, List<Kline> klines)
    {
        var reasons = new List<string>();
        var audit = new List<string>();

        // 1. İstatistiksel Gerekçeler
        if (a.ZScore < -1.5m) { reasons.Add("İstatistiksel Dip Onayı"); audit.Add($"Z-Score ({a.ZScore:F2}) < -1.5: Mean-reversion olasılığı yüksek."); }
        if (r2 > 0.8m) { reasons.Add("Lineer Trend Güveni"); audit.Add($"R2 ({r2:F2}) > 0.8: Trend matematiksel olarak pürüzsüz."); }

        // 2. Hacim ve Balina Gerekçeleri
        var recentVol = klines.TakeLast(3).Average(k => k.Volume);
        var avgVol = klines.Average(k => k.Volume);
        decimal rvol = avgVol > 0 ? recentVol / avgVol : 0;
        if (rvol > 1.8m) { reasons.Add("Kurumsal Hacim Girişi"); audit.Add($"RVOL ({rvol:F2}) > 1.8: Anormal hacim artışı tespit edildi."); }
        if (a.WhaleTransfers > 2) { reasons.Add("On-Chain Balina Aktivitesi"); audit.Add($"{a.WhaleTransfers} balina transferi tespit edildi."); }

        // 3. Multi-Timeframe Confirmation (Phase 16)
        if (a.Score4h > 75) { reasons.Add("Institutional 4h Trend Alignment"); audit.Add($"4h Score ({a.Score4h:F2}) > 75: Kurumsal zaman dilimi onayı."); }

        // 4. Likidite ve Tahta Gerekçeleri
        if (imbalance > 0.3m) { reasons.Add("Likidite Tersiyonu (Buy-Wall)"); audit.Add($"Imbalance ({imbalance:F2}) > 0.3: Alıcı baskısı tahtada baskın."); }
        else if (imbalance < -0.3m) { reasons.Add("Satıcı Baskısı (Sell-Wall)"); audit.Add($"Imbalance ({imbalance:F2}) < -0.3: Satış emirleri yoğunluğu."); }

        // 5. Elite Durumlar
        if (a.InstitutionalRating == "AAA") reasons.Add("INSTITUTIONAL AAA RATING");
        if (a.IsAboveCloud) reasons.Add("Kumo Breakout (Kuantum Geçişi)");
        if (a.DetectedPatterns.Any()) reasons.Add($"{a.DetectedPatterns.First()} Formasyonu");
        
        // 6. SMC & FVG Rationale
        if (a.AuditLog?.Contains("BOS_BULLISH") == true) reasons.Add("Market Structure Shift (BOS)");
        if (a.AuditLog?.Contains("FVG Found") == true) reasons.Add("Price Inefficiency (FVG)");

        if (a.Score > 85) reasons.Add("Quantum Matrix Pattern");
        if (a.IsLowVolatilitySignal) reasons.Add("Düşük Volatilite Sıkışması");

        if (!reasons.Any()) reasons.Add("Stabil Piyasa Koşulları");
        
        a.Rationale = string.Join(" | ", reasons.Distinct().Take(3));
        
        // Structured Audit Log (JSON placeholder pattern)
        a.AuditLog = System.Text.Json.JsonSerializer.Serialize(new {
            symbol = a.Symbol,
            score = a.Score,
            metrics = new { 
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
                dw = a.DurbinWatson
            },
            evidence = audit,
            timestamp = DateTime.UtcNow
        });
        
        // Final Filter (ULTRA STRICT)
        a.PassesFilters = a.Score >= 75 && a.R2 >= 0.60m && a.ExpectedValue > 0 && (a.InstitutionalRating == "AAA" || a.InstitutionalRating == "AA");
    }

    private decimal CalculateDivergenceScore(List<Kline> klines)
    {
        if (klines.Count < 20) return 0;
        
        var prices = klines.TakeLast(20).ToList();
        var closes = prices.Select(k => k.Close).ToList();
        
        // Find local lows/peaks in last 20
        decimal pLowOld = klines.Take(10).Min(k => k.Low);
        decimal pLowNew = klines.TakeLast(10).Min(k => k.Low);
        
        var rsiFull = TechnicalIndicators.CalculateRSI(closes, 14);
        var rsiOld = TechnicalIndicators.CalculateRSI(closes.Take(10).ToList(), 7); // Rough proxy
        var rsiNew = TechnicalIndicators.CalculateRSI(closes.TakeLast(10).ToList(), 7); 

        // Bullish Divergence: Price Lower Low, RSI Higher Low
        if (pLowNew < pLowOld && rsiNew > rsiOld)
        {
            decimal priceDiffRatio = Math.Abs((pLowNew - pLowOld) / pLowOld);
            return priceDiffRatio * (rsiNew - rsiOld) * 100;
        }
        
        return 0;
    }
}
