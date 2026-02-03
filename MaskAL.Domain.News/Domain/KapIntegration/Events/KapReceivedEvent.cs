using System;
using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.News.Domain.EventDrivenSignals.KapIntegration.Events;

/// <summary>
/// Yeni bir KAP bildirimi alındığında fırlatılan entegrasyon olayı.
/// Bu olay, duygu analizi ve otomatik emir iletim süreçlerini tetikler.
/// </summary>
public record KapReceivedEvent : IntegrationEvent
{
    /// <summary>
    /// KAP bildiriminin sistemdeki benzersiz kimliği.
    /// </summary>
    public required Guid AnnouncementId { get; init; }

    /// <summary>
    /// İlgili şirketin borsa kodu (Örn: SASA, EREGL).
    /// </summary>
    public required string CompanyTicker { get; init; }

    /// <summary>
    /// Bildirimin başlığı veya konusu.
    /// </summary>
    public required string Subject { get; init; }

    /// <summary>
    /// Bildirim tipi (Örn: "Yeni İş İlişkisi", "Sermaye Artırımı").
    /// </summary>
    public required string DisclosureType { get; init; }

    /// <summary>
    /// Analiz edilmek üzere haberin kısa özeti veya tam metni.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Haber kaynağının güvenilirliği (KAP için her zaman 1.0/Maksimum).
    /// </summary>
    public double ReliabilityScore { get; init; } = 1.0;
}