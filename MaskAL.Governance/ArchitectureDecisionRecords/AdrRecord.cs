namespace MaskAL.Governance.ArchitectureDecisionRecords;
public class AdrRecord {
    public string AdrId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Context { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Consequences { get; set; } = string.Empty;
    public DateTime DecisionDate { get; set; } = DateTime.UtcNow;
    public AdrDecisionType DecisionType { get; set; }
}
