using System;

namespace MaskAL.Governance.RiskRegistry;

/// <summary>
/// Yönetişim katmanında takip edilen tekil bir risk kaydı.
/// </summary>
public record RiskItem
{
    /// <summary>
    /// Benzersiz Risk ID (Örn: RSK-2026-001)
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Riskin tanımı.
    /// </summary>
    public required string Title { get; init; }

    public required string Description { get; init; }

    public RiskCategory Category { get; init; }

    /// <summary>
    /// Gerçekleşme olasılığı (1 ile 5 arası).
    /// </summary>
    public int Likelihood { get; init; }

    /// <summary>
    /// Gerçekleşirse yaratacağı etki (1 ile 5 arası).
    /// </summary>
    public int Impact { get; init; }

    /// <summary>
    /// Risk Skoru = Olasılık x Etki.
    /// (Otomatik Hesaplanır)
    /// </summary>
    public int RiskScore => Likelihood * Impact;

    /// <summary>
    /// Hesaplanan skora göre ciddiyet seviyesi.
    /// </summary>
    public RiskSeverity Severity => RiskScore switch
    {
        <= 5 => RiskSeverity.Low,
        <= 10 => RiskSeverity.Medium,
        <= 19 => RiskSeverity.High,
        _ => RiskSeverity.Critical
    };

    /// <summary>
    /// Riski azaltmak için planlanan aksiyonlar.
    /// (Örn: "Cache mekanizması devreye alınacak", "AI modeli yeniden eğitilecek")
    /// </summary>
    public required string MitigationPlan { get; init; }

    /// <summary>
    /// Riskten sorumlu kişi veya departman.
    /// </summary>
    public required string Owner { get; init; }

    public RiskStatus Status { get; init; } = RiskStatus.Identified;

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; init; }
}