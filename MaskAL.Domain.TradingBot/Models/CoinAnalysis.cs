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
    public decimal BollingerUpper { get; set; }
    public decimal BollingerMiddle { get; set; }
    public decimal BollingerLower { get; set; }
    
    // Hacim İndikatörleri
    public decimal OBV { get; set; }
    public decimal VWAP { get; set; }
    
    // Orderbook
    public decimal BidAskRatio { get; set; }
    public decimal Spread { get; set; }
    
    // Skor
    public decimal Score { get; set; }
    public string TrendDirection { get; set; } = "NEUTRAL"; // UP, DOWN, NEUTRAL
    public bool IsPumpDetected { get; set; }
    public bool PassesFilters { get; set; }
    
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
}
