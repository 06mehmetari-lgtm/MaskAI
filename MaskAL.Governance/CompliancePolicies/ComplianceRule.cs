using System;

namespace MaskAL.Governance.CompliancePolicies;

/// <summary>
/// Sistemin çalışma anında (Runtime) denetleyeceği tekil bir uyum kuralı.
/// </summary>
public record ComplianceRule
{
    /// <summary>
    /// Kural Kodu (Örn: "REG-SPK-001")
    /// </summary>
    public required string RuleId { get; init; }

    /// <summary>
    /// Hangi regülasyona ait olduğu.
    /// </summary>
    public RegulationType Regulation { get; init; }

    /// <summary>
    /// Kuralın teknik tanımı.
    /// Örn: "Aynı IP'den 1 saniyede max 10 emir gelebilir."
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Bu kural ihlal edilirse işlem engellenmeli mi?
    /// True: İşlem (Trade) anında reddedilir (Blocking).
    /// False: İşlem yapılır ama Audit loguna "Şüpheli" olarak düşer (Monitoring).
    /// </summary>
    public bool IsBlocking { get; init; }

    /// <summary>
    /// Kural ihlal edildiğinde kullanıcıya veya loglara dönecek yasal uyarı mesajı.
    /// </summary>
    public required string ViolationMessage { get; init; }

    /// <summary>
    /// Bu kural hangi serviste uygulanacak? (Örn: "TradingEngine", "Identity")
    /// </summary>
    public required string TargetComponent { get; init; }

    /// <summary>
    /// Kuralın yürürlüğe giriş tarihi.
    /// </summary>
    public DateTime EffectiveDate { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Kural aktif mi? (Regülasyonlar değişebilir).
    /// </summary>
    public bool IsActive { get; init; } = true;
}