namespace MaskAL.Observability.Logging.ApplicationLogs;

/// <summary>
/// Performance/latency logs.
/// </summary>
public sealed record PerformanceLog : ILogEntry
{
    public string LogId { get; init; } = Guid.NewGuid().ToString("N");
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public ObservabilityLogLevel Level { get; init; } = ObservabilityLogLevel.Info;
    public string Source { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IDictionary<string, object>? Properties { get; init; }

    // PerformanceLog specific
    public string OperationName { get; init; } = string.Empty;
    public long DurationMs { get; init; }
    public bool IsSuccess { get; init; } = true;
    public PerformanceEventType EventType { get; init; }
    public int? RetryCount { get; init; }
    public bool? IsTimeout { get; init; }
    public long? MemoryBytesUsed { get; init; }
    public int? ThreadId { get; init; }
}

public enum PerformanceEventType
{
    Request = 0,
    DatabaseQuery = 1,
    ExternalApiCall = 2,
    CacheAccess = 3,
    MessageProcessing = 4,
    AIInference = 5,
    FileOperation = 6
}

/// <summary>
/// Performance tracker - otomatik duration ölçümü.
/// </summary>
public sealed class PerformanceTracker : IDisposable
{
    private readonly System.Diagnostics.Stopwatch _sw;
    private readonly string _operationName;
    private readonly string _correlationId;
    private readonly string _source;
    private readonly ILogSink _sink;
    private readonly PerformanceEventType _eventType;
    private bool _disposed;
    private bool _isSuccess = true;

    public PerformanceTracker(string operationName, string correlationId, string source, ILogSink sink, PerformanceEventType eventType = PerformanceEventType.Request)
    {
        _operationName = operationName;
        _correlationId = correlationId;
        _source = source;
        _sink = sink;
        _eventType = eventType;
        _sw = System.Diagnostics.Stopwatch.StartNew();
    }

    public void MarkFailed() => _isSuccess = false;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _sw.Stop();

        var log = new PerformanceLog
        {
            OperationName = _operationName,
            CorrelationId = _correlationId,
            Source = _source,
            DurationMs = _sw.ElapsedMilliseconds,
            IsSuccess = _isSuccess,
            EventType = _eventType,
            Level = _sw.ElapsedMilliseconds > 1000 ? ObservabilityLogLevel.Warning : ObservabilityLogLevel.Info,
            Message = $"{_operationName} completed in {_sw.ElapsedMilliseconds}ms"
        };

        _sink.WriteAsync(log).ConfigureAwait(false);
    }
}
