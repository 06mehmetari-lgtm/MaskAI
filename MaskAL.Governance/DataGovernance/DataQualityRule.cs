namespace MaskAL.Governance.DataGovernance;

/// <summary>
/// Veri kalitesini ölçen kural seti.
/// </summary>
public record DataQualityRule
{
    public required string RuleId { get; init; }

    /// <summary>
    /// Hangi veri varlığına uygulanacak?
    /// </summary>
    public required string TargetAssetId { get; init; }

    /// <summary>
    /// Kural Tipi: NullCheck, RangeCheck, FormatCheck, Uniqueness
    /// </summary>
    public required string RuleType { get; init; }

    /// <summary>
    /// Kuralın teknik tanımı (Expression veya SQL).
    /// Örn: "Price > 0 AND Volume >= 100"
    /// </summary>
    public required string Expression { get; init; }

    /// <summary>
    /// Bu kural bozulursa veri akışı durmalı mı?
    /// True: Hatalı veri sisteme giremez (Data Firewall).
    /// False: Sadece uyarı üretilir.
    /// </summary>
    public bool IsBlocking { get; init; }

    /// <summary>
    /// Veri kalitesi minimum kabul oranı (0.0 - 1.0 arası).
    /// %99.9 temiz olmalı gibi.
    /// </summary>
    public double Threshold { get; init; } = 0.99;
}