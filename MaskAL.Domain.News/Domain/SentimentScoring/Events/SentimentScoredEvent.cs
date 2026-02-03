using MaskAL.EventPlatform.EventSchemas.Base;
using MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;

namespace MaskAL.Domain.News.Domain.SentimentScoring.Events;

/// <summary>
/// Bir haberin duygu analizi tamamlandığında fırlatılan olay.
/// </summary>
public record SentimentScoredEvent : IntegrationEvent
{
    public required Guid ArticleId { get; init; }
    public required SentimentScore Score { get; init; }
    public string? RelatedSymbol { get; init; }
}