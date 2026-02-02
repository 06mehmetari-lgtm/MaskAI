namespace MaskAL.Regulation.GDPR.AutomatedDecisionRules;
public class AIExplainabilityPolicy { 
    public bool RequiresHumanReview { get; set; } = true; 
    public string ExplanationLevel { get; set; } = "Detailed"; 
}
