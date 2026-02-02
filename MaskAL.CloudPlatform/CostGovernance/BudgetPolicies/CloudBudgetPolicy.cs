namespace MaskAL.CloudPlatform.CostGovernance.BudgetPolicies;
public class CloudBudgetPolicy {
    public decimal MonthlyWarningThreshold { get; set; } = 8000.00m;
    public bool UseSpotInstancesForTraining { get; set; } = true; // AI eğitimini ucuzlatmak için
}
