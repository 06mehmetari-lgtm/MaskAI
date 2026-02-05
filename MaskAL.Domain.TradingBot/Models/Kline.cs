namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Mum verisi (OHLCV - Open, High, Low, Close, Volume)
/// </summary>
public class Kline
{
    public string Symbol { get; set; } = string.Empty;
    public string Interval { get; set; } = string.Empty; // 1m, 5m, 15m, 1h, 4h, 1d
    public long OpenTime { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public decimal Volume { get; set; }
    public long CloseTime { get; set; }
    public decimal QuoteAssetVolume { get; set; }
    public int NumberOfTrades { get; set; }
    public decimal TakerBuyBaseAssetVolume { get; set; }
    public decimal TakerBuyQuoteAssetVolume { get; set; }
    
    /// <summary>
    /// Mum kapandı mı? (WebSocket'ten gelen veri için)
    /// </summary>
    public bool IsClosed { get; set; }
}
