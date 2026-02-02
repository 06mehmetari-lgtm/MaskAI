namespace MaskAL.Governance.CompliancePolicies;
public class ComplianceRule {
    public RegulationType Regulation { get; set; }
    public string RuleCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;
}
