namespace MaskAL.Regulation.KVKK;
public enum DataCategory { Public, Internal, Confidential, Restricted }
public class PersonalDataPolicy { 
    public DataCategory Category { get; set; } = DataCategory.Restricted;
    public bool RequiresExplicitConsent { get; set; } = true;
    public TimeSpan RetentionPeriod { get; set; } = TimeSpan.FromDays(3650); // 10 Yıl
}
