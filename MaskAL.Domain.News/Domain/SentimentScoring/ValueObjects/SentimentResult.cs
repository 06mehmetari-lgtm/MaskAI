namespace MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;
public record SentimentResult(double Score, string Label, DateTime ProcessedAt);
