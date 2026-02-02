namespace MaskAL.Experience.AnalystDashboard.AIDecisionExplorer;

public class DecisionTraceView {
    public string DecisionId { get; set; } = string.Empty;
    public string ModelConfidence { get; set; } = "98.4%";
    public string ExplainabilityReference { get; set; } = string.Empty; // Link to SHAP/LIME
}
