namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Açık pozisyon; SL/TP ve trailing stop ile risk yönetimi (rapor B.4).
/// </summary>
/// <remarks>
/// FAZ 5: InitialStopLoss açılışta ve kademe dolumunda atanır; trailing stop sadece kâr eşiğinden sonra StopLoss'u yukarı çeker ve asla InitialStopLoss'un altına indirmez.
/// </remarks>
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

    // ULTRA BOT EKLEMELERİ
    public string Rationale { get; set; } = string.Empty; // Robotun bu işlemi açma gerekçesi (SMC/Formasyon)
    public decimal StopLoss { get; set; }                 // Dinamik Zarar Durdur (trailing ile yukarı çekilebilir)
    /// <summary>Orijinal SL; açılışta veya kademe dolumunda atanır. Trailing stop asla bu değerin altına inmez (rapor B.4, Faz 5).</summary>
    public decimal InitialStopLoss { get; set; }
    public decimal TakeProfit { get; set; }               // Dinamik Kâr Al
    public bool TrailingStopEnabled { get; set; }         // İz süren stop aktif mi?
    public decimal LastPeakPrice { get; set; }            // Trailing stop takibi için görülen en yüksek fiyat
    public double R2 { get; set; }                        // İşlemin güven skoru (Scanner'dan gelir)
    /// <summary>MANUAL = kullanıcı butonu, BOT_DISCOVERED = Scanner A/AA/AAA otomatik alım, LADDER_FILL = kademe 2/3 dolumu ile açıldı.</summary>
    public string TriggerSource { get; set; } = "MANUAL";

    /// <summary>FAZ 6 (rapor B.3, 6.2): Açılışta veya kademe dolumunda SL/TP hesaplamak için kullanılan ATR. 0 ise fallback (EntryPrice * %2) kullanılır.</summary>
    public decimal ATRAtOpen { get; set; }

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
