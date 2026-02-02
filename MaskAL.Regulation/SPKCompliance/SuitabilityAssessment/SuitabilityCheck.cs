
namespace MaskAL.Regulation.SPKCompliance.SuitabilityAssessment;
public class SuitabilityCheck { 
    public bool IsUserSuitable(int userRiskScore, int assetRiskLevel) => userRiskScore >= assetRiskLevel; 
}
