namespace MaskAL.CloudPlatform.CostGovernance.BudgetPolicies;

/// <summary>
/// Bulut maliyetlerini kontrol altında tutan politika.
/// FinOps prensiplerine göre tasarlanmıştır.
/// </summary>
public class CloudBudgetPolicy
{
    public string PolicyId => "FINOPS-001";
    public string Description => "Aylık bulut bütçesi ve kaynak limitleri";

    // Aylık maksimum bütçe (Dolar bazında)
    public decimal MonthlyBudgetLimitUSD { get; set; } = 5000.00m;

    // Alarm seviyesi (%80'e gelince uyarı ver)
    public int AlertThresholdPercent { get; set; } = 80;

    // Gereksiz sunucuları (Idle) kapatma kuralı
    public bool AutoShutdownIdleResources { get; set; } = true;

    /// <summary>
    /// Bir departman bütçesini aştı mı kontrol et.
    /// </summary>
    public bool IsBudgetExceeded(decimal currentSpending)
    {
        return currentSpending > MonthlyBudgetLimitUSD;
    }

    /// <summary>
    /// K8s namespace başına maksimum CPU limiti (ResourceQuota için referans)
    /// </summary>
    public int MaxCpuPerNamespace { get; set; } = 100; // 100 Core

    /// <summary>
    /// K8s namespace başına maksimum RAM limiti
    /// </summary>
    public int MaxMemoryPerNamespaceGB { get; set; } = 256; // 256 GB
}