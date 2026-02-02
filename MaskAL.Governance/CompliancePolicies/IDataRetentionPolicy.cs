namespace MaskAL.Governance.CompliancePolicies;
public interface IDataRetentionPolicy {
    int GetRetentionDays(RegulationType type);
}
