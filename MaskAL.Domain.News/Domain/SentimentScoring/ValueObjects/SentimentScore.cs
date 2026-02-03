namespace MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects
{
    public record SentimentScore
    {
        public double Polarity { get; init; }
        public double Subjectivity { get; init; }
        public double Confidence { get; init; }

        public string SentimentLabel => Polarity switch
        {
            > 0.2 => "Bullish",
            < -0.2 => "Bearish",
            _ => "Neutral"
        };
    }
}