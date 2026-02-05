namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Açık pozisyon
/// </summary>
public class Position
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }        // Miktar (coin)
    public decimal EntryPrice { get; set; }      // Giriş fiyatı
    public decimal CurrentPrice { get; set; }    // Anlık fiyat
    public decimal UnrealizedPnL { get; set; }   // Gerçekleşmemiş kâr/zarar
    public decimal UnrealizedPnLPercent { get; set; }
    public decimal InvestedAmount { get; set; }  // Yatırılan tutar (USDT)
    public decimal CurrentValue { get; set; }    // Anlık değer (USDT)
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public PositionStatus Status { get; set; } = PositionStatus.OPEN;
    
    /// <summary>
    /// Pozisyon süresini hesapla
    /// </summary>
    public TimeSpan Duration => DateTime.UtcNow - OpenedAt;
}

public enum PositionStatus
{
    OPEN,
    CLOSED
}
