namespace MaskAL.Edge.ApiGateway.RateLimiting;
public interface IRateLimitPolicy { bool Check(string clientId); }
