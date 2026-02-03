using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.Trading.Domain.Signals.Events;

public record SignalGeneratedEvent : IntegrationEvent
{
    public required string Symbol { get; init; }
    public required string SignalType { get; init; } // "StrongBuy", "Buy", "Hold", "Sell", "StrongSell"
    public decimal ConfidenceScore { get; init; } // 0.0 - 1.0 arası güven endeksi
    public decimal TargetPrice { get; init; }
    public string Reason { get; init; } = string.Empty;
}