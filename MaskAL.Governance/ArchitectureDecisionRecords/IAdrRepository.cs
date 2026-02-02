namespace MaskAL.Governance.ArchitectureDecisionRecords;
public interface IAdrRepository {
    IEnumerable<AdrRecord> GetRecords();
    void ProposeDecision(AdrRecord record);
}
