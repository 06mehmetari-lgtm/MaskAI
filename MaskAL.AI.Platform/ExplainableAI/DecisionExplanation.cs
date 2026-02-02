namespace MaskAL.AI.Platform.ExplainableAI;
public class DecisionExplanation { 
    public string ModelId { get; set; } = string.Empty;
    public Dictionary<string, double> FeatureImpact { get; set; } = new();
    public string HumanReadableSummary { get; set; } = string.Empty;
}
