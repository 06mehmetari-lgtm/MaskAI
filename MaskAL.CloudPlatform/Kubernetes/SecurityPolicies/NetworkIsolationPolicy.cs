namespace MaskAL.CloudPlatform.Kubernetes.SecurityPolicies;

/// <summary>
/// Kubernetes içindeki ağ izolasyon kuralları (Zero Trust).
/// Hangi servis hangisiyle konuşabilir?
/// </summary>
public class NetworkIsolationPolicy
{
    public bool AllowInternetAccess { get; set; } = false; // Varsayılan: İnternet kapalı

    // Sadece bu portlara izin ver
    public int[] AllowedInboundPorts { get; set; } = new[] { 443, 8080 };

    // Veritabanına sadece kimler erişebilir?
    public string[] DatabaseAccessWhitelist { get; set; } = new[]
    {
        "trading-engine-pod",
        "identity-authority-pod"
    };

    // Diğer tüm trafiği engelle (Deny All)
    public bool DefaultDenyAllIngress { get; set; } = true;
}