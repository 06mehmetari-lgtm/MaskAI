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
            // 1. Veri çek
            var ticker = await _binanceClient.Get24hTickerAsync(symbol);
            var klines = await _binanceClient.GetKlinesAsync(symbol, "1h", 200);
            var orderbook = await _binanceClient.GetOrderBookAsync(symbol, 20);

            if (klines.Count < 50) return null; // Yeterli veri yok

            // 2. İndikatörleri hesapla
            var closes = klines.Select(k => k.Close).ToList();
            
            var rsi = TechnicalIndicators.CalculateRSI(closes);
            var (macd, signal, histogram) = TechnicalIndicators.CalculateMACD(closes);
            var ema20 = TechnicalIndicators.CalculateEMA(closes, 20);
            var ema50 = TechnicalIndicators.CalculateEMA(closes, 50);
            var ema200 = TechnicalIndicators.CalculateEMA(closes, 200);
            var adx = TechnicalIndicators.CalculateADX(klines);
            var atr = TechnicalIndicators.CalculateATR(klines);
            var (bollingerUpper, bollingerMiddle, bollingerLower) = TechnicalIndicators.CalculateBollingerBands(closes);
            var (stochK, stochD) = TechnicalIndicators.CalculateStochastic(klines);
            var obv = TechnicalIndicators.CalculateOBV(klines);
            var vwap = TechnicalIndicators.CalculateVWAP(klines);

            // 3. Orderbook analizi
            var bidAskRatio = orderbook.Imbalance;
            var spread = orderbook.Asks.FirstOrDefault()?.Price - orderbook.Bids.FirstOrDefault()?.Price ?? 0;
            var spreadPercent = ticker.LastPrice > 0 ? (spread / ticker.LastPrice) * 100 : 0;

            var analysis = new CoinAnalysis
            {
                Symbol = symbol,
                CurrentPrice = ticker.LastPrice,
                Change24h = ticker.PriceChangePercent,
                Volume24h = ticker.QuoteVolume,
                
                // Trend
                EMA20 = ema20,
                EMA50 = ema50,
                EMA200 = ema200,
                MACD = macd,
                MACDSignal = signal,
                MACDHistogram = histogram,
                ADX = adx,
                
                // Momentum
                RSI = rsi,
                StochK = stochK,
                StochD = stochD,
                
                // Volatilite
                ATR = atr,
                BollingerUpper = bollingerUpper,
                BollingerMiddle = bollingerMiddle,
                BollingerLower = bollingerLower,
                
                // Hacim
                OBV = obv,
                VWAP = vwap,
                
                // Orderbook
                BidAskRatio = bidAskRatio,
                Spread = spreadPercent
            };

            // 4. Trend yönü belirle
            analysis.TrendDirection = DetermineTrend(analysis);

            // 5. Pump detection
            analysis.IsPumpDetected = DetectPump(ticker, klines);

            // 6. Filtreleri uygula
            analysis.PassesFilters = ApplyFilters(analysis);

            // 7. Skor hesapla
            if (analysis.PassesFilters)
            {
                analysis.Score = CalculateScore(analysis);
            }

            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing {Symbol}", symbol);
            return null;
        }
    }

    private string DetermineTrend(CoinAnalysis analysis)
    {
        var price = analysis.CurrentPrice;
        var ema20 = analysis.EMA20;
        var ema50 = analysis.EMA50;

        if (price > ema20 && ema20 > ema50 && analysis.MACD > analysis.MACDSignal)
            return "UP";
        else if (price < ema20 && ema20 < ema50 && analysis.MACD < analysis.MACDSignal)
            return "DOWN";
        else
            return "NEUTRAL";
    }

    private bool DetectPump(Ticker ticker, List<Kline> klines)
    {
        // Son 1 saatteki değişim
        if (klines.Count < 2) return false;

        var last1h = klines.TakeLast(1).FirstOrDefault();
        var prev1h = klines.TakeLast(2).FirstOrDefault();

        if (last1h == null || prev1h == null) return false;

        var change1h = ((last1h.Close - prev1h.Close) / prev1h.Close) * 100;
        var avgVolume = klines.TakeLast(24).Average(k => k.Volume);

        // Anormal artış + yüksek hacim = pump
        if (change1h > 15 && last1h.Volume > avgVolume * 3)
            return true;

        return false;
    }

    private bool ApplyFilters(CoinAnalysis analysis)
    {
        // Minimum hacim
        if (analysis.Volume24h < 10_000_000) return false;

        // Spread kontrolü
        if (analysis.Spread > 0.1m) return false;

        // Volatilite kontrolü
        var atrPercent = analysis.CurrentPrice > 0 ? (analysis.ATR / analysis.CurrentPrice) * 100 : 0;
        if (atrPercent < 0.5m || atrPercent > 5m) return false;

        // 24s değişim kontrolü
        if (analysis.Change24h < -10 || analysis.Change24h > 50) return false;

        // Pump eleme
        if (analysis.IsPumpDetected) return false;

        // Minimum trend gücü
        if (analysis.ADX < 20) return false;

        return true;
    }

    private decimal CalculateScore(CoinAnalysis analysis)
    {
        decimal score = 0;

        // TREND (30 puan)
        if (analysis.CurrentPrice > analysis.EMA20) score += 10;
        if (analysis.EMA20 > analysis.EMA50) score += 10;
        if (analysis.MACD > analysis.MACDSignal) score += 5;
        if (analysis.ADX > 25) score += 5;

        // MOMENTUM (25 puan)
        if (analysis.RSI >= 40 && analysis.RSI <= 60) score += 15; // Sweet spot
        else if (analysis.RSI >= 30 && analysis.RSI <= 70) score += 10;
        
        if (analysis.StochK > analysis.StochD) score += 10;

        // LİKİDİTE (20 puan)
        if (analysis.Volume24h > 50_000_000) score += 10;
        else if (analysis.Volume24h > 20_000_000) score += 5;
        
        if (analysis.Spread < 0.05m) score += 10;
        else if (analysis.Spread < 0.1m) score += 5;

        // VOLATİLİTE (15 puan)
        var atrPercent = analysis.CurrentPrice > 0 ? (analysis.ATR / analysis.CurrentPrice) * 100 : 0;
        if (atrPercent >= 1m && atrPercent <= 3m) score += 15;
        else if (atrPercent >= 0.5m && atrPercent <= 5m) score += 10;

        // ORDERBOOK (10 puan)
        if (analysis.BidAskRatio > 1.2m) score += 10; // Alım baskısı
        else if (analysis.BidAskRatio > 1.0m) score += 5;

        return Math.Round(score, 0);
    }
}
