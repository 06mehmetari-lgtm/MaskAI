
namespace MaskAL.Regulation.SPKCompliance.SuitabilityAssessment;
public class SuitabilityAssessment { 
    public bool Validate(int userRiskScore, int assetRiskScore) => userRiskScore >= assetRiskScore; 
}
