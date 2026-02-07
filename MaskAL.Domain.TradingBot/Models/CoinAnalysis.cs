namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Bir coinin detaylı analiz sonucu
/// </summary>
public class CoinAnalysis
{
    public string Symbol { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public decimal Change24h { get; set; }
    public decimal Volume24h { get; set; }
    
    // Trend İndikatörleri
    public decimal EMA20 { get; set; }
    public decimal EMA50 { get; set; }
    public decimal EMA200 { get; set; }
    public decimal MACD { get; set; }
    public decimal MACDSignal { get; set; }
    public decimal MACDHistogram { get; set; }
    public decimal ADX { get; set; }
    
    // Momentum İndikatörleri
    public decimal RSI { get; set; }
    public decimal StochK { get; set; }
    public decimal StochD { get; set; }
    
    // Volatilite İndikatörleri
    public decimal ATR { get; set; }
    public decimal nATR { get; set; } // Normalized ATR (%)
    public decimal Volatility24h { get; set; }
    public decimal Volatility7d { get; set; }
    public decimal BollingerUpper { get; set; }
    public decimal BollingerMiddle { get; set; }
    public decimal BollingerLower { get; set; }
    
    // İstatistiksel Modelleme
    public decimal ZScore { get; set; }
    public decimal RegressionSlope { get; set; }
    public decimal R2 { get; set; } // R-Squared (Güvenilirlik Katsayısı)
    public decimal ConfidenceScore { get; set; } // |Slope| * R2
    public decimal ProbabilityRise { get; set; }
    public decimal ProbabilityFall { get; set; }
    public decimal ExpectedValue { get; set; } // EV = (Pwin * AvgWin) - (Plose * AvgLoss)
    public decimal KellyFraction { get; set; } // f*
    public decimal OptimalF { get; set; } // Adjusted Kelly
    public decimal DurbinWatson { get; set; } // Autocorrelation test
    public decimal DivergenceScore { get; set; } // RSI/Price divergence
    
    // Ichimoku Cloud
    public decimal IchimokuTenkan { get; set; }
    public decimal IchimokuKijun { get; set; }
    public decimal IchimokuSenkouA { get; set; }
    public decimal IchimokuSenkouB { get; set; }
    public bool IsAboveCloud { get; set; }
    /// <summary>FAZ 9 (F.4): 4h Ichimoku bulutunun üstünde mi; AA için zorunlu.</summary>
    public bool IsAboveCloud4h { get; set; }

    // Candlestick Patterns
    public List<string> DetectedPatterns { get; set; } = new();

    // Pivot Points
    public decimal PivotPoint { get; set; }
    public decimal Support1 { get; set; }
    public decimal Resistance1 { get; set; }
    
    // Hacim İndikatörleri
    public decimal OBV { get; set; }
    public decimal VWAP { get; set; }
    
    // Finansal Detaylar
    public string Rationale { get; set; } = string.Empty; // Bullish/Bearish nedenleri
    public decimal BTC_Correlation { get; set; }
    
    // Multi-Layer Scoring
    public decimal Score1m { get; set; }
    public decimal Score5m { get; set; }
    public decimal Score1h { get; set; }
    public decimal Score4h { get; set; } // Institutional TF
    public decimal BuyDepth { get; set; } // Top 20 bid volume
    public decimal SellDepth { get; set; } // Top 20 ask volume
    public decimal OrderbookImbalance { get; set; } // (Buy - Sell) / (Buy + Sell)
    public decimal RecommendedQuantity { get; set; } // Volatility Adjusted Sizing
    /// <summary>FAZ 10 (F.3): Hesaplamada kullanılan işlem başına risk (USDT) — nATR'ye göre 50 veya 100.</summary>
    public decimal EffectiveRiskPerTradeUsdt { get; set; }
    public string ExecutionType { get; set; } = "LIMIT"; // LIMIT (Maker) or MARKET (Taker)
    
    // Skor
    public decimal Score { get; set; }
    public string TrendDirection { get; set; } = "NEUTRAL"; // UP, DOWN, NEUTRAL
    public string InstitutionalRating { get; set; } = "B"; // AAA, AA, A, B, C
    public bool IsPumpDetected { get; set; }
    public bool IsDumpDetected { get; set; }
    public bool PassesFilters { get; set; }
    
    // YENİ: Akıllı Karar ve Fallback
    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }
    public bool IsFallbackSignal { get; set; }
    public bool IsLowVolatilitySignal { get; set; }
    
    // YENİ: Risk Yönetimi ve Trailing
    public decimal BreakEvenStop { get; set; }
    public decimal TrailingStop { get; set; }
    public List<decimal> ProfitLadder { get; set; } = new();
    
    // YENİ: Shadow Trading (Paper Mode)
    public decimal ShadowEntryPrice { get; set; }
    public decimal ShadowPnL { get; set; } // Virtual Profit/Loss
    public bool IsShadowTradeActive { get; set; }
    
    // YENİ: Karar Gerekçeleri ve Denetim (Phase 15)
    public int WhaleTransfers { get; set; } // On-Chain Whale activity placeholder
    public decimal SentimentScore { get; set; } // Social Media Sentiment placeholder
    public string AuditLog { get; set; } = string.Empty; // Structured JSON log of the decision process
    
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
}
