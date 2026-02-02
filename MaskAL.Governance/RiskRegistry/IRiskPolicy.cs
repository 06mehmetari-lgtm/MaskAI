namespace MaskAL.Governance.RiskRegistry;
public interface IRiskPolicy {
    bool IsRiskAcceptable(RiskItem risk);
    void RegisterRisk(RiskItem risk);
}
