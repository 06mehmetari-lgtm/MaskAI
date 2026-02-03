using System;

namespace MaskAL.Domain.Market.Domain.MarketAnomaly.ValueObjects;

/// <summary>
/// Bir anomali taramasının sonucunu temsil eden Değer Nesnesi.
/// </summary>
public record AnomalyDetectionResult
{
    public required string Symbol { get; init; }
    
    // Anomali tipi: "FlashCrash", "PumpAndDump", "GhostLiquidity"
    public required string AnomalyType { get; init; } 
    
    // Tespitin doğruluk oranı (0.00 - 1.00)
    public double ConfidenceScore { get; init; } 
    
    public string Description { get; init; } = string.Empty;
    
    public DateTime DetectedAt { get; init; } = DateTime.UtcNow;

    // Kritiklik seviyesi
    public bool IsActionRequired => ConfidenceScore > 0.85; 
}