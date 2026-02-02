namespace MaskAL.Regulation.GDPR.AutomatedDecisionRules;
public class ProcessingRecord { 
    public string Purpose { get; set; } = "AI Portfolio Optimization"; 
    public string LegalBasis { get; set; } = "Explicit Consent"; 
    public bool IsAutomatedDecision { get; set; } = true;
}
