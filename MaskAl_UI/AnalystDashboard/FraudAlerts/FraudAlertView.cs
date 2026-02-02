namespace MaskAL.Experience.AnalystDashboard.FraudAlerts;
public class FraudAlertView {
    public string AlertId { get; set; } = Guid.NewGuid().ToString();
    public string RiskLevel { get; set; } = "High";
    public string SuspiciousActivity { get; set; } = string.Empty;
}
