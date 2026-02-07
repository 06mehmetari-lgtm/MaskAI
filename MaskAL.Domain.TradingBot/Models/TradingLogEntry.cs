namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Alım/satım, kademe, SL/TP/trailing ve atlama olayları için tek kayıt. Log sayfasında listelenir.
/// </summary>
public class TradingLogEntry
{
    public long Id { get; set; }
    public DateTime TimestampUtc { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string? Symbol { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Reason { get; set; }
    /// <summary>Zarar/kar analizi için detaylı açıklama: neden alındı, neden satıldı, neden zarar etti vb.</summary>
    public string? Explanation { get; set; }
    public string? CalculationSummary { get; set; }
    public string? DetailJson { get; set; }
    public string? Side { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? Price2 { get; set; }
    public decimal? Price3 { get; set; }
    public decimal? OldValue { get; set; }
    public decimal? NewValue { get; set; }
    public string? OldValueLabel { get; set; }
    public string? NewValueLabel { get; set; }
    public string? Rating { get; set; }
    public decimal? Score { get; set; }
    public int? PositionId { get; set; }
    public int? OrderId { get; set; }
    public string? CloseReason { get; set; }
    public string? Extra { get; set; }
}
