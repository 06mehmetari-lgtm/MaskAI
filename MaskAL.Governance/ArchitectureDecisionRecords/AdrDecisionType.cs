namespace MaskAL.Governance.ArchitectureDecisionRecords;

/// <summary>
/// Mimari kararın yaşam döngüsü durumunu belirtir.
/// Bu yapı, teknik borcun ve mimari evrimin izlenmesini sağlar.
/// </summary>
public enum AdrDecisionType
{
    /// <summary>
    /// Karar henüz tartışma aşamasında.
    /// </summary>
    Proposed = 0,

    /// <summary>
    /// Karar onaylandı ve uygulamaya alındı.
    /// </summary>
    Accepted = 1,

    /// <summary>
    /// Karar reddedildi.
    /// </summary>
    Rejected = 2,

    /// <summary>
    /// Karar eskidi ve yeni bir ADR tarafından geçersiz kılındı.
    /// </summary>
    Deprecated = 3,

    /// <summary>
    /// Daha üst bir karar (Superceding ADR) tarafından ezildi.
    /// </summary>
    Superseded = 4
}