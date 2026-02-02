namespace MaskAL.Governance.RiskRegistry;
public class RiskItem {
    public string RiskCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RiskSeverity Severity { get; set; }
    public RiskStatus Status { get; set; }
    public string MitigationPlan { get; set; } = string.Empty;
}
