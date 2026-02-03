namespace MaskAL.Observability.SIEMIntegration.LogForwarders;

/// <summary>
/// Log forwarding interface - SIEM sistemlerine log gönderimi.
/// </summary>
public interface ILogForwarder
{
    string ForwarderName { get; }
    SIEMType TargetSIEM { get; }
    Task ForwardAsync(SecurityLogEntry entry, CancellationToken ct = default);
    Task ForwardBatchAsync(IEnumerable<SecurityLogEntry> entries, CancellationToken ct = default);
}

public enum SIEMType
{
    Splunk = 0,
    ElasticSearch = 1,
    AzureSentinel = 2,
    Datadog = 3,
    Custom = 99
}

/// <summary>
/// SIEM'e gönderilecek güvenlik log entry.
/// </summary>
public sealed record SecurityLogEntry
{
    public string EventId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public SecurityEventSeverity Severity { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string? SourceIp { get; init; }
    public string? TargetIp { get; init; }
    public string? UserId { get; init; }
    public string? Action { get; init; }
    public string? Outcome { get; init; }
    public string? Description { get; init; }
    public IDictionary<string, string>? ExtendedProperties { get; init; }
}

public enum SecurityEventSeverity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

/// <summary>
/// Console log forwarder - development için.
/// </summary>
public sealed class ConsoleLogForwarder : ILogForwarder
{
    public string ForwarderName => "Console";
    public SIEMType TargetSIEM => SIEMType.Custom;

    public Task ForwardAsync(SecurityLogEntry entry, CancellationToken ct = default)
    {
        var color = entry.Severity switch
        {
            SecurityEventSeverity.Critical => ConsoleColor.Red,
            SecurityEventSeverity.High => ConsoleColor.DarkRed,
            SecurityEventSeverity.Medium => ConsoleColor.Yellow,
            _ => ConsoleColor.Gray
        };
        Console.ForegroundColor = color;
        Console.WriteLine($"[SIEM] [{entry.Severity}] {entry.EventType}: {entry.Description}");
        Console.ResetColor();
        return Task.CompletedTask;
    }

    public Task ForwardBatchAsync(IEnumerable<SecurityLogEntry> entries, CancellationToken ct = default)
    {
        foreach (var entry in entries) ForwardAsync(entry, ct);
        return Task.CompletedTask;
    }
}
