namespace MaskAL.CloudPlatform.DisasterRecovery.RPO_RTO_Definitions;
public class ResilienceKPIs {
    public int MaxAllowedDataLossSeconds { get; set; } = 5; // RPO (Recovery Point Objective)
    public int MaxRecoveryTimeMinutes { get; set; } = 15; // RTO (Recovery Time Objective)
}
