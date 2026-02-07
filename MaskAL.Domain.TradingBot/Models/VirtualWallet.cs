namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Sanal cüzdan - Paper trading için
/// </summary>
public class VirtualWallet
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public decimal InitialBalance { get; set; }  // Başlangıç bakiyesi (USDT)
    public decimal CurrentBalance { get; set; }  // Anlık serbest bakiye
    public decimal LockedBalance { get; set; }   // Açık emirlerde kilitli
    public decimal TotalValue { get; set; }      // Bakiye + pozisyon değeri
    /// <summary>Zirve toplam değer (drawdown hesabı için).</summary>
    public decimal PeakTotalValue { get; set; }
    public decimal TotalPnL { get; set; }        // Toplam kâr/zarar
    public decimal TotalPnLPercent { get; set; } // Yüzde kâr/zarar
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Kullanılabilir bakiye (serbest + kilitli)
    /// </summary>
    public decimal AvailableBalance => CurrentBalance + LockedBalance;
}
