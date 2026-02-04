namespace MaskAL.AI.Platform.SentimentAnalysis;

public record SentimentResult(
    string Text,
    double Score, // -1.0 (Bearish) to +1.0 (Bullish)
    string Label, // "Bullish", "Neutral", "Bearish"
    DateTime AnalyzedAt
);
