using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;

/// <summary>
/// Bir haber veya metnin detaylı duygu analizi sonucunu temsil eden Değer Nesnesi.
/// </summary>
public record SentimentResult
{
    // Temel Skorlar
    public double Polarity { get; init; } // -1.0 ile 1.0 arası
    public double Confidence { get; init; } // 0.0 ile 1.0 arası

    // Analiz Detayları
    public string ModelName { get; init; } = "Unknown";
    public DateTime AnalyzedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Analiz sırasında tespit edilen ve skoru etkileyen anahtar kelimeler.
    /// </summary>
    public IReadOnlyList<string> ImpactfulKeywords { get; init; } = new List<string>().AsReadOnly();

    /// <summary>
    /// Analiz durumunu belirtir (Örn: "Success", "Partial", "Failed").
    /// </summary>
    public string Status { get; init; } = "Success";

    /// <summary>
    /// Sinyal üretimi için kullanılan ağırlıklı duygu etiketi.
    /// </summary>
    public string Label => Polarity switch
    {
        > 0.6 => "Strongly Bullish",
        > 0.1 => "Bullish",
        < -0.6 => "Strongly Bearish",
        < -0.1 => "Bearish",
        _ => "Neutral"
    };

    /// <summary>
    /// Skoru normalize eden yardımcı özellik.
    /// </summary>
    public bool IsReliable => Confidence > 0.75;
}