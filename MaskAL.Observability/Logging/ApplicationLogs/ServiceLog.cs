namespace MaskAL.Observability.Logging.ApplicationLogs;

/// <summary>
/// Servis yaşam döngüsü logları.
/// </summary>
public sealed record ServiceLog : ILogEntry
{
    public string LogId { get; init; } = Guid.NewGuid().ToString("N");
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public ObservabilityLogLevel Level { get; init; } = ObservabilityLogLevel.Info;
    public string Source { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IDictionary<string, object>? Properties { get; init; }

    // ServiceLog specific
    public string ServiceName { get; init; } = string.Empty;
    public ServiceEventType EventType { get; init; }
    public string? Version { get; init; }
    public string? Environment { get; init; }
    public string? InstanceId { get; init; }
}

public enum ServiceEventType
{
    Starting = 0,
    Started = 1,
    Stopping = 2,
    Stopped = 3,
    HealthCheck = 4,
    ConfigurationChanged = 5,
    DependencyConnected = 6,
    DependencyDisconnected = 7
}
