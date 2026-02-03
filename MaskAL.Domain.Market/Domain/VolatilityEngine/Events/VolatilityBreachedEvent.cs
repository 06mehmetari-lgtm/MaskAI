using System;

namespace MaskAL.Domain.Market.Domain.VolatilityEngine.Events;

/// <summary>
/// Oynaklık limitleri aşıldığında fırlatılan Domain Event.
/// </summary>
public record VolatilityBreachedEvent
{
    public required string Symbol { get; init; }
    public decimal CurrentVolatility { get; init; }
    public decimal ThresholdLimit { get; init; }
    public string Severity { get; init; } = "Warning"; // Warning, Critical, Panic
    public DateTime EventTime { get; init; } = DateTime.UtcNow;
}