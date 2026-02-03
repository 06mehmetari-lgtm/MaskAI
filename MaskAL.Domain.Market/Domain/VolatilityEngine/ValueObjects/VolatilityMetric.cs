using System;

namespace MaskAL.Domain.Market.Domain.VolatilityEngine.ValueObjects;

/// <summary>
/// Bir varlığın belirli bir periyottaki oynaklık (volatilite) değerini temsil eden Değer Nesnesi.
/// </summary>
public record VolatilityMetric
{
    public required string Symbol { get; init; }

    // Standart Sapma ($σ$) veya ATR tabanlı volatilite değeri
    public decimal VolatilityScore { get; init; }

    public string CalculationMethod { get; init; } = "StandardDeviation";

    public TimeSpan TimeFrame { get; init; } // Örn: 15 Dakika, 1 Saat

    public DateTime CalculatedAt { get; init; } = DateTime.UtcNow;

    // Risk seviyesini belirleyen yardımcı özellik
    public string RiskLevel => VolatilityScore switch
    {
        < 0.02m => "Low",
        < 0.05m => "Medium",
        _ => "High"
    };
}