namespace MaskAL.Edge.ApiGateway.Throttling;

/// <summary>
/// Throttle kuralı - eşzamanlı istek limitleri.
/// Rate limit süre bazlı, throttle anlık eşzamanlılık bazlı.
/// </summary>
public sealed class ThrottleRule
{
    public string RuleId { get; init; } = string.Empty;
    public int MaxConcurrentRequests { get; init; } = 100;
    public int MaxConcurrentPerUser { get; init; } = 10;
    public bool IsEnabled { get; init; } = true;
    public int QueueSize { get; init; } = 50;
    public TimeSpan QueueTimeout { get; init; } = TimeSpan.FromSeconds(30);
    public IReadOnlyList<string>? ApplicableRoutes { get; init; }
}
