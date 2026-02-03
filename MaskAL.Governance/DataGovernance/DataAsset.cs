using System;
using System.Collections.Generic;

namespace MaskAL.Governance.DataGovernance;

/// <summary>
/// MaskAL ekosistemindeki herhangi bir veri kaynağının (Table, Stream, File)
/// yönetişim kaydı.
/// </summary>
public record DataAsset
{
    /// <summary>
    /// Benzersiz Varlık ID (Örn: "ASSET-TBL-USERS")
    /// </summary>
    public required string AssetId { get; init; }

    /// <summary>
    /// Varlığın teknik adı (Örn: "public.users")
    /// </summary>
    public required string PhysicalName { get; init; }

    public required DataDomain Domain { get; init; }

    public DataSensitivity Sensitivity { get; init; }

    /// <summary>
    /// Verinin sahibi olan ekip veya mikroservis.
    /// </summary>
    public required string DataOwner { get; init; }

    /// <summary>
    /// İçinde Kişisel Veri (PII) barındırıyor mu?
    /// True ise: Maskeleme olmadan loglanamaz, AI eğitimine ham verilemez.
    /// </summary>
    public bool ContainsPii { get; init; }

    /// <summary>
    /// Bu veri AI model eğitimi için kalitesi onaylanmış mı?
    /// </summary>
    public bool IsAiTrainingReady { get; init; }

    /// <summary>
    /// Verinin yenilenme sıklığı (SLA takibi için).
    /// Örn: "Realtime", "Daily", "Static"
    /// </summary>
    public required string RefreshRate { get; init; }

    /// <summary>
    /// Verinin kökeni. (Bu veri nereden türedi?)
    /// Data Lineage için kullanılır.
    /// </summary>
    public List<string> UpstreamSources { get; init; } = new();

    public DateTime RegisteredAt { get; init; } = DateTime.UtcNow;
}