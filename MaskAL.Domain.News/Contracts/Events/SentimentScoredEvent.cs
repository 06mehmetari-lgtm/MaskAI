using System;
using MaskAL.EventPlatform.EventSchemas.Base;
using MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;

namespace MaskAL.Domain.News.Contracts.Events;

/// <summary>
/// Bir haberin duygu analizi (Sentiment Analysis) tamamlandığında 
/// dış sistemlere fırlatılan resmi entegrasyon kontratı.
/// </summary>
public record SentimentScoredEvent : IntegrationEvent
{
    /// <summary>
    /// Analiz edilen haberin sistemdeki benzersiz kimliği.
    /// </summary>
    public required Guid ArticleId { get; init; }

    /// <summary>
    /// NLP motorundan gelen Polarity, Confidence ve Subjectivity verilerini içeren skor paketi.
    /// </summary>
    public required SentimentScore Score { get; init; }

    /// <summary>
    /// Haberin doğrudan ilgili olduğu varlık sembolü (Örn: BTC, ETH, THYAO).
    /// </summary>
    public string? RelatedSymbol { get; init; }

    /// <summary>
    /// Analizin yapıldığı AI modelinin versiyonu (Audit/Denetim için).
    /// </summary>
    public string ModelContext { get; init; } = "Sentiment-v1-Production";
}