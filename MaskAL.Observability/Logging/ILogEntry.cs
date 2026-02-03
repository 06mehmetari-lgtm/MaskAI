namespace MaskAL.Observability.Logging;

/// <summary>
/// Log seviyesi - öncelik sıralaması.
/// </summary>
public enum ObservabilityLogLevel
{
    Trace = 0,
    Debug = 1,
    Info = 2,
    Warning = 3,
    Error = 4,
    Critical = 5
}

/// <summary>
/// Tüm log entry'lerin implement etmesi gereken interface.
/// 
/// NEDEN: Structured logging için standart format.
/// CorrelationId zorunlu - distributed tracing için kritik.
/// </summary>
public interface ILogEntry
{
    string LogId { get; }
    string CorrelationId { get; }
    DateTime TimestampUtc { get; }
    ObservabilityLogLevel Level { get; }
    string Source { get; }
    string Message { get; }
    IDictionary<string, object>? Properties { get; }
}

/// <summary>
/// Temel log entry implementasyonu.
/// </summary>
public record LogEntry : ILogEntry
{
    public string LogId { get; init; } = Guid.NewGuid().ToString("N");
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public ObservabilityLogLevel Level { get; init; } = ObservabilityLogLevel.Info;
    public string Source { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IDictionary<string, object>? Properties { get; init; }
}

/// <summary>
/// Log sink interface - log'ların nereye yazılacağını belirler.
/// </summary>
public interface ILogSink
{
    string SinkName { get; }
    Task WriteAsync(ILogEntry entry, CancellationToken ct = default);
    Task WriteBatchAsync(IEnumerable<ILogEntry> entries, CancellationToken ct = default);
}

/// <summary>
/// Console log sink - development için.
/// </summary>
public sealed class ConsoleLogSink : ILogSink
{
    public string SinkName => "Console";

    public Task WriteAsync(ILogEntry entry, CancellationToken ct = default)
    {
        var color = entry.Level switch
        {
            ObservabilityLogLevel.Error or ObservabilityLogLevel.Critical => ConsoleColor.Red,
            ObservabilityLogLevel.Warning => ConsoleColor.Yellow,
            ObservabilityLogLevel.Info => ConsoleColor.White,
            _ => ConsoleColor.Gray
        };
        Console.ForegroundColor = color;
        Console.WriteLine($"[{entry.TimestampUtc:HH:mm:ss}] [{entry.Level}] [{entry.CorrelationId[..8]}] {entry.Source}: {entry.Message}");
        Console.ResetColor();
        return Task.CompletedTask;
    }

    public Task WriteBatchAsync(IEnumerable<ILogEntry> entries, CancellationToken ct = default)
    {
        foreach (var entry in entries) WriteAsync(entry, ct);
        return Task.CompletedTask;
    }
}
