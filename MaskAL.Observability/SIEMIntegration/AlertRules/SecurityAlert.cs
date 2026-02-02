namespace MaskAL.Observability.SIEMIntegration.AlertRules;

public class SecurityAlert
{
    public string AlertType { get; set; } = "SuspiciousActivity";
    public string SourceIp { get; set; } = string.Empty;
    public DateTime AlertTime { get; set; } = DateTime.UtcNow;
    public string Payload { get; set; } = string.Empty;
}
