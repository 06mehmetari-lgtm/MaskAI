namespace MaskAL.Governance.DataGovernance;
public class DataAsset {
    public string Name { get; set; } = string.Empty;
    public DataClassification Classification { get; set; }
    public int RetentionInDays { get; set; }
    public bool IsMaskingRequired { get; set; }
}
