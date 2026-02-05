namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// 24 saatlik ticker verisi (Binance /api/v3/ticker/24hr)
/// </summary>
public class Ticker
{
    public string Symbol { get; set; } = string.Empty;
    public decimal LastPrice { get; set; }
    public decimal PriceChange { get; set; }
    public decimal PriceChangePercent { get; set; }
    public decimal HighPrice { get; set; }
    public decimal LowPrice { get; set; }
    public decimal Volume { get; set; }
    public decimal QuoteVolume { get; set; }
    public long OpenTime { get; set; }
    public long CloseTime { get; set; }
    public int Count { get; set; } // İşlem sayısı
    public DateTime LastUpdateTime { get; set; } = DateTime.UtcNow;
}
