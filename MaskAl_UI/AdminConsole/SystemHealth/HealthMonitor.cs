namespace MaskAL.Experience.AdminConsole.SystemHealth;

public class HealthMonitor {
    public string ServiceName { get; set; } = string.Empty;
    public string Status { get; set; } = "Healthy";
    public long LatencyMs { get; set; }
}
