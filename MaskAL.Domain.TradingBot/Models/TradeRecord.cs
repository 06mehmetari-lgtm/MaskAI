namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Tamamlanmış işlem (Trade)
/// </summary>
public class TradeRecord
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public OrderSide Side { get; set; }
    public decimal Quantity { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal ExitPrice { get; set; }
    public decimal RealizedPnL { get; set; }        // Gerçekleşen kâr/zarar (USDT)
    public decimal RealizedPnLPercent { get; set; } // Yüzde kâr/zarar
    public decimal Commission { get; set; }         // Toplam komisyon
    public DateTime OpenedAt { get; set; }
    public DateTime ClosedAt { get; set; }
    public TimeSpan Duration { get; set; }
    public string CloseReason { get; set; } = "MANUAL"; // MANUAL, STOP_LOSS, TAKE_PROFIT
    
    /// <summary>
    /// Kazanan mı kaybeden mi?
    /// </summary>
    public bool IsWinner => RealizedPnL > 0;
}
