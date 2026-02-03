using System;
using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.Market.Domain.MarketAnomaly.Events;

/// <summary>
/// Piyasa anomalisi tespit edildiğinde fırlatılan kritik olay.
/// </summary>
public record AnomalyDetectedEvent : IntegrationEvent
{
    public required string Symbol { get; init; }
    public required string AnomalyType { get; init; }
    public double Severity { get; init; } // 0-100 arası şiddet
    public string Recommendation { get; init; } = "HaltTrading"; // Varsayılan: İşlemleri Durdur
}