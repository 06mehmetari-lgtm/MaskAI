using System;
using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.News.Domain.NewsAggregation.Events;

// IntegrationEvent'ten türediği için artık SourceService'i tanıyacak.
public record NewsReceivedEvent : IntegrationEvent
{
    public required Guid ArticleId { get; init; }
    public required string Title { get; init; }
    public required string Source { get; init; }
    public string? RelatedSymbol { get; init; }
}