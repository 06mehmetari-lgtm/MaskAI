namespace MaskAL.Edge.ApiGateway.RateLimiting;
public class RateLimitRule { public string ClientType { get; set; } = string.Empty; public int RequestsPerMinute { get; set; } public bool IsHardLimit { get; set; } }
