namespace MaskAL.Governance.VendorManagement;
public class VendorProfile {
    public string VendorName { get; set; } = string.Empty;
    public VendorRiskLevel RiskLevel { get; set; }
    public bool HasExitStrategy { get; set; }
}
