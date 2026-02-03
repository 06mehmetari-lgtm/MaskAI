using System;
using System.Collections.Generic;

namespace MaskAL.Governance.ArchitectureDecisionRecords;

/// <summary>
/// Tek bir Mimari Karar Kaydını (ADR) temsil eder.
/// Neden-Sonuç ilişkisi, bağlam ve sonuçları içerir.
/// </summary>
public record AdrRecord
{
    /// <summary>
    /// Benzersiz ADR Kimliği (Örn: ADR-001)
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Kararın kısa ve net başlığı.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Kararı alan kişi veya kurul.
    /// </summary>
    public required string Owner { get; init; }

    /// <summary>
    /// Kararın durumu (Kabul, Red vb.)
    /// </summary>
    public AdrDecisionType Status { get; init; }

    /// <summary>
    /// Kararın alındığı tarih.
    /// </summary>
    public DateTime DecisionDate { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Bağlam: Bu kararı almaya bizi iten sorun neydi?
    /// </summary>
    public required string Context { get; init; }

    /// <summary>
    /// Karar: Ne yapmaya karar verdik?
    /// </summary>
    public required string Decision { get; init; }

    /// <summary>
    /// Sonuçlar: Bu kararın iyi ve kötü yan etkileri neler?
    /// (Trade-off analizi burada tutulur)
    /// </summary>
    public string? Consequences { get; init; }

    /// <summary>
    /// İlgili teknik etiketler (Örn: "Database", "Security", "Latency")
    /// </summary>
    public List<string> Tags { get; init; } = new();

    /// <summary>
    /// Bu kararın etkilediği regülasyon maddeleri (Varsa).
    /// </summary>
    public string? ComplianceReferenceId { get; init; }
}