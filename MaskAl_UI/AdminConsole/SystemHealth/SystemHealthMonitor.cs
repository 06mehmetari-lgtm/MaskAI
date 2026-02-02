namespace MaskAL.Experience.AdminConsole.SystemHealth;
public class SystemHealthMonitor {
    public string ServiceName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public double LatencyMs { get; set; }
    public DateTime LastHeartbeat { get; set; }
}
