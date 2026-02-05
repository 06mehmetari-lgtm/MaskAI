namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Gerçekleşen işlem (Trade)
/// </summary>
public class Trade
{
    public string Symbol { get; set; } = string.Empty;
    public long Id { get; set; }
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
    public long Time { get; set; }
    public bool IsBuyerMaker { get; set; } // true = satış, false = alış
    public bool IsBestMatch { get; set; }
    
    /// <summary>
    /// Alış mı satış mı?
    /// </summary>
    public string Side => IsBuyerMaker ? "SELL" : "BUY";
}
