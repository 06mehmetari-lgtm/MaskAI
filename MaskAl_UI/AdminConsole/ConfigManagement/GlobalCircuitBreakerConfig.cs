namespace MaskAL.Experience.AdminConsole.ConfigManagement;
public class GlobalCircuitBreakerConfig {
    public bool IsEmergencyStopActive { get; set; }
    public decimal ThresholdLimit { get; set; }
}
