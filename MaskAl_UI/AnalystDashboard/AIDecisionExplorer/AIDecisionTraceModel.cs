namespace MaskAL.Experience.AnalystDashboard.AIDecisionExplorer;
public class AIDecisionTraceModel {
    public string DecisionId { get; set; } = string.Empty;
    public string ModelId { get; set; } = string.Empty;
    public Dictionary<string, double> FeatureWeights { get; set; } = new();
    public string ExplanationSummary { get; set; } = string.Empty;
}
