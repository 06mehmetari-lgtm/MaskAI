namespace MaskAL.Operations.MonitoringPlaybooks.Runbooks;
public class CriticalFailureRunbook {
    public string[] Steps => new[] { 
        "1. Check Database Connectivity", 
        "2. Verify Kafka Clusters", 
        "3. Alert On-Call Engineer" 
    };
}
