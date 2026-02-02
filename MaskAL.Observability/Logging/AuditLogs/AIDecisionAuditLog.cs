namespace MaskAL.Observability.Logging.AuditLogs;

public class AIDecisionAuditLog
{
    public string DecisionId { get; set; } = Guid.NewGuid().ToString();
    public string ModelVersion { get; set; } = "v1.0.0";
    public string InputFeaturesHash { get; set; } = string.Empty;
    public string ExplanationRef { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string ResultAction { get; set; } = string.Empty; // Buy/Sell/Hold
}
