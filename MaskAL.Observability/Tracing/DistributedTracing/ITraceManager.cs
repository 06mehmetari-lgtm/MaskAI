using System.Diagnostics;

namespace MaskAL.Observability.Tracing.DistributedTracing;

/// <summary>
/// Trace context - distributed tracing için span bilgileri.
/// OpenTelemetry compatible.
/// </summary>
public interface ITraceContext
{
    string TraceId { get; }
    string SpanId { get; }
    string? ParentSpanId { get; }
    string OperationName { get; }
    DateTime StartTimeUtc { get; }
    TimeSpan Duration { get; }
    SpanKind Kind { get; }
    SpanStatus Status { get; }
    IDictionary<string, string> Tags { get; }
    IReadOnlyList<SpanEvent> Events { get; }
}

public enum SpanKind
{
    Internal = 0,
    Server = 1,
    Client = 2,
    Producer = 3,
    Consumer = 4
}

public enum SpanStatus
{
    Unset = 0,
    Ok = 1,
    Error = 2
}

public sealed record SpanEvent(string Name, DateTime TimestampUtc, IDictionary<string, string>? Attributes = null);

/// <summary>
/// Trace manager - span lifecycle management.
/// </summary>
public interface ITraceManager
{
    ISpan StartSpan(string operationName, SpanKind kind = SpanKind.Internal);
    ISpan? CurrentSpan { get; }
    void InjectContext(IDictionary<string, string> carrier);
    ISpan? ExtractContext(IDictionary<string, string> carrier);
}

/// <summary>
/// Active span interface.
/// </summary>
public interface ISpan : IDisposable
{
    string TraceId { get; }
    string SpanId { get; }
    string OperationName { get; }
    void SetTag(string key, string value);
    void SetStatus(SpanStatus status, string? description = null);
    void AddEvent(string name, IDictionary<string, string>? attributes = null);
    void RecordException(Exception ex);
}

/// <summary>
/// In-memory trace manager.
/// </summary>
public sealed class InMemoryTraceManager : ITraceManager
{
    private static readonly AsyncLocal<InMemorySpan?> _currentSpan = new();
    private readonly List<ITraceContext> _completedSpans = new();

    public ISpan? CurrentSpan => _currentSpan.Value;

    public ISpan StartSpan(string operationName, SpanKind kind = SpanKind.Internal)
    {
        var parent = _currentSpan.Value;
        var span = new InMemorySpan(operationName, kind, parent?.TraceId, parent?.SpanId, this);
        _currentSpan.Value = span;
        return span;
    }

    public void InjectContext(IDictionary<string, string> carrier)
    {
        if (_currentSpan.Value is not null)
        {
            carrier["traceparent"] = $"00-{_currentSpan.Value.TraceId}-{_currentSpan.Value.SpanId}-01";
        }
    }

    public ISpan? ExtractContext(IDictionary<string, string> carrier)
    {
        if (carrier.TryGetValue("traceparent", out var traceparent))
        {
            var parts = traceparent.Split('-');
            if (parts.Length >= 3)
            {
                var span = new InMemorySpan("extracted", SpanKind.Server, parts[1], parts[2], this);
                _currentSpan.Value = span;
                return span;
            }
        }
        return null;
    }

    internal void OnSpanCompleted(InMemorySpan span)
    {
        lock (_completedSpans) _completedSpans.Add(span);
        _currentSpan.Value = null;
    }

    public IReadOnlyList<ITraceContext> GetCompletedSpans() => _completedSpans;
}

public sealed class InMemorySpan : ISpan, ITraceContext
{
    private readonly InMemoryTraceManager _manager;
    private readonly Stopwatch _sw;
    private readonly List<SpanEvent> _events = new();
    private readonly Dictionary<string, string> _tags = new();

    public string TraceId { get; }
    public string SpanId { get; } = Guid.NewGuid().ToString("N")[..16];
    public string? ParentSpanId { get; }
    public string OperationName { get; }
    public DateTime StartTimeUtc { get; } = DateTime.UtcNow;
    public TimeSpan Duration => _sw.Elapsed;
    public SpanKind Kind { get; }
    public SpanStatus Status { get; private set; } = SpanStatus.Unset;
    public IDictionary<string, string> Tags => _tags;
    public IReadOnlyList<SpanEvent> Events => _events;

    public InMemorySpan(string operationName, SpanKind kind, string? traceId, string? parentSpanId, InMemoryTraceManager manager)
    {
        OperationName = operationName;
        Kind = kind;
        TraceId = traceId ?? Guid.NewGuid().ToString("N");
        ParentSpanId = parentSpanId;
        _manager = manager;
        _sw = Stopwatch.StartNew();
    }

    public void SetTag(string key, string value) => _tags[key] = value;
    public void SetStatus(SpanStatus status, string? description = null)
    {
        Status = status;
        if (description != null) _tags["otel.status_description"] = description;
    }
    public void AddEvent(string name, IDictionary<string, string>? attributes = null) => _events.Add(new SpanEvent(name, DateTime.UtcNow, attributes));
    public void RecordException(Exception ex)
    {
        SetStatus(SpanStatus.Error, ex.Message);
        _tags["exception.type"] = ex.GetType().Name;
        _tags["exception.message"] = ex.Message;
    }

    public void Dispose()
    {
        _sw.Stop();
        _manager.OnSpanCompleted(this);
    }
}
