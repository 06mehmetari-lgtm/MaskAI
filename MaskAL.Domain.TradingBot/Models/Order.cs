namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Emir (Order)
/// </summary>
public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public OrderType Type { get; set; }          // MARKET, LIMIT
    public OrderSide Side { get; set; }          // BUY, SELL
    public decimal Quantity { get; set; }        // Miktar (coin)
    public decimal? LimitPrice { get; set; }     // Limit emri için hedef fiyat
    public decimal ExecutedPrice { get; set; }   // Gerçekleşen fiyat
    public decimal Commission { get; set; }      // Komisyon (USDT)
    public decimal Slippage { get; set; }        // Kayma (USDT)
    public OrderStatus Status { get; set; } = OrderStatus.PENDING;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExecutedAt { get; set; }
    public string? ErrorMessage { get; set; }

    // ULTRA BOT EKLEMELERİ
    public string Rationale { get; set; } = string.Empty; // Emrin verilme gerekçesi
    public bool IsLadderOrder { get; set; }               // Kademeli giriş emri mi?
    public int LadderStage { get; set; }                  // Kademe numarası (1, 2, 3)
}

public enum OrderType
{
    MARKET,  // Anında gerçekleşir
    LIMIT    // Fiyat hedefine ulaşınca gerçekleşir
}

public enum OrderSide
{
    BUY,
    SELL
}

public enum OrderStatus
{
    PENDING,    // Beklemede
    FILLED,     // Gerçekleşti
    CANCELLED   // İptal edildi
}
