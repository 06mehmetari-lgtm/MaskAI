using System;
using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.Market.Domain.Events;

/// <summary>
/// Fiyat değişimini temsil eden resmi kontrat. 
/// Bu event, türev işlemler ve marj kontrolleri için tetikleyici unsurdur.
/// </summary>
public record PriceChangedContractEvent : IntegrationEvent
{
    public required string Symbol { get; init; }

    public decimal NewPrice { get; init; }

    public decimal OldPrice { get; init; }

    /// <summary>
    /// Fiyat değişim yüzdesi: $$ \Delta \% = \frac{P_{new} - P_{old}}{P_{old}} \times 100 $$
    /// </summary>
    public decimal ChangePercentage => OldPrice != 0 ? ((NewPrice - OldPrice) / OldPrice) * 100 : 0;

    /// <summary>
    /// Bu fiyat değişiminin tetiklediği bir Governance kuralı var mı?
    /// </summary>
    public string? TriggeredPolicyId { get; init; }

    public DateTime EffectiveAt { get; init; } = DateTime.UtcNow;
}