namespace MaskAL.CloudPlatform.Kubernetes.SecurityPolicies;
public class NetworkIsolationPolicy {
    public string PolicyName => "ZeroTrustInside";
    public bool AllowInterServiceCommunication => false; // Sadece white-list olanlar konuşabilir
}
