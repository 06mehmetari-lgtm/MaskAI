namespace MaskAL.Observability.FraudMonitoring.RuleBasedDetection;

public class FraudRule
{
    public string RuleName { get; set; } = string.Empty;
    public bool IsTriggered { get; set; }
    public string RiskLevel { get; set; } = "High"; // Low, Medium, High, Critical
}
