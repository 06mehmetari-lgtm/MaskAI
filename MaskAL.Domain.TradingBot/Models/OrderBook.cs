namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Orderbook (Emir defteri) - Alış/Satış emirleri
/// </summary>
public class OrderBook
{
    public string Symbol { get; set; } = string.Empty;
    public long LastUpdateId { get; set; }
    public List<OrderBookEntry> Bids { get; set; } = new(); // Alış emirleri
    public List<OrderBookEntry> Asks { get; set; } = new(); // Satış emirleri
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Bid/Ask dengesizliği (>1 = alım baskısı, <1 = satım baskısı)
    /// </summary>
    public decimal Imbalance => CalculateImbalance();
    
    private decimal CalculateImbalance()
    {
        var bidVolume = Bids.Take(10).Sum(b => b.Quantity);
        var askVolume = Asks.Take(10).Sum(a => a.Quantity);
        return askVolume > 0 ? bidVolume / askVolume : 1;
    }
}

public class OrderBookEntry
{
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
}
