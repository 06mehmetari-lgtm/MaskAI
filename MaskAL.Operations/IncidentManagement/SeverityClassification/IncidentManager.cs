namespace MaskAL.Operations.IncidentManagement.SeverityClassification;
public enum IncidentSeverity { SEV1_Critical, SEV2_High, SEV3_Minor }
public class IncidentManager {
    public string CreateIncident(string title, IncidentSeverity severity) {
        return $"INC-{Guid.NewGuid().ToString().Substring(0,8).ToUpper()}";
    }
}
