namespace MaskAL.AI.Platform.SentimentAnalysis;

public class MarketSentimentAnalyzer
{
    // Simple keyword-based sentiment analysis for demonstration
    // In production, this would use ML.NET or Azure Cognitive Services
    
    private static readonly Dictionary<string, double> _bullishKeywords = new()
    {
        { "yükseliş", 1.0 }, { "artış", 0.8 }, { "kazanç", 0.9 },
        { "rally", 1.0 }, { "gain", 0.8 }, { "surge", 0.9 },
        { "boom", 1.0 }, { "profit", 0.7 }, { "growth", 0.6 }
    };

    private static readonly Dictionary<string, double> _bearishKeywords = new()
    {
        { "düşüş", -1.0 }, { "kayıp", -0.9 }, { "kriz", -1.0 },
        { "crash", -1.0 }, { "loss", -0.8 }, { "decline", -0.7 },
        { "recession", -1.0 }, { "risk", -0.5 }, { "fall", -0.6 }
    };

    public SentimentResult Analyze(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new SentimentResult(text, 0, "Neutral", DateTime.UtcNow);

        var lowerText = text.ToLower();
        double score = 0;
        int matchCount = 0;

        foreach (var (keyword, weight) in _bullishKeywords)
        {
            if (lowerText.Contains(keyword))
            {
                score += weight;
                matchCount++;
            }
        }

        foreach (var (keyword, weight) in _bearishKeywords)
        {
            if (lowerText.Contains(keyword))
            {
                score += weight;
                matchCount++;
            }
        }

        // Normalize score
        if (matchCount > 0)
            score /= matchCount;

        // Clamp to [-1, 1]
        score = Math.Max(-1.0, Math.Min(1.0, score));

        var label = score switch
        {
            > 0.3 => "Bullish",
            < -0.3 => "Bearish",
            _ => "Neutral"
        };

        return new SentimentResult(text, score, label, DateTime.UtcNow);
    }
}
