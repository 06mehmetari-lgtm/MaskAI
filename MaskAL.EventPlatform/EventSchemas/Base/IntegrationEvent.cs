using System;

namespace MaskAL.EventPlatform.EventSchemas.Base;

/// <summary>
/// Sistemdeki tüm olayların (Event) türediği temel sınıf.
/// "Record" tipi kullanıyoruz çünkü olaylar değiştirelemez (Immutable) olmalıdır.
/// </summary>
public abstract record IntegrationEvent
{
    /// <summary>
    /// Olayın benzersiz kimliği (Traceability için).
    /// </summary>
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Olayın gerçekleştiği tarih (UTC).
    /// </summary>
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Olayı üreten mikroservisin adı (Örn: "TradingEngine").
    /// </summary>
    public string SourceService { get; init; } = "Unknown";

    /// <summary>
    /// İşlemi başlatan kullanıcının veya sistemin ID'si (Correlation ID).
    /// </summary>
    public string CorrelationId { get; init; } = string.Empty;



}