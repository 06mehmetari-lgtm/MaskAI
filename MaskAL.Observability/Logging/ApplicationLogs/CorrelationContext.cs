namespace MaskAL.Observability.Logging.ApplicationLogs;

/// <summary>
/// Request correlation context - distributed tracing için.
/// AsyncLocal ile thread-safe correlation ID propagation.
/// </summary>
public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> _correlationId = new();
    private static readonly AsyncLocal<string?> _parentSpanId = new();
    private static readonly AsyncLocal<string?> _traceId = new();
    private static readonly AsyncLocal<Dictionary<string, string>?> _baggage = new();

    /// <summary>
    /// Current correlation ID - tüm servisler arasında aynı kalır.
    /// </summary>
    public static string CorrelationId
    {
        get => _correlationId.Value ?? GenerateId();
        set => _correlationId.Value = value;
    }

    /// <summary>
    /// Parent span ID - distributed tracing için.
    /// </summary>
    public static string? ParentSpanId
    {
        get => _parentSpanId.Value;
        set => _parentSpanId.Value = value;
    }

    /// <summary>
    /// Trace ID - OpenTelemetry compatibility.
    /// </summary>
    public static string TraceId
    {
        get => _traceId.Value ?? CorrelationId;
        set => _traceId.Value = value;
    }

    /// <summary>
    /// Baggage - context propagation için ek bilgiler.
    /// </summary>
    public static IDictionary<string, string> Baggage
    {
        get => _baggage.Value ??= new Dictionary<string, string>();
    }

    /// <summary>
    /// Yeni correlation context başlat.
    /// </summary>
    public static IDisposable BeginScope(string? correlationId = null, string? traceId = null)
    {
        return new CorrelationScope(correlationId ?? GenerateId(), traceId);
    }

    /// <summary>
    /// Context'i temizle.
    /// </summary>
    public static void Clear()
    {
        _correlationId.Value = null;
        _parentSpanId.Value = null;
        _traceId.Value = null;
        _baggage.Value = null;
    }

    private static string GenerateId() => Guid.NewGuid().ToString("N");

    private sealed class CorrelationScope : IDisposable
    {
        private readonly string? _previousCorrelationId;
        private readonly string? _previousTraceId;

        public CorrelationScope(string correlationId, string? traceId)
        {
            _previousCorrelationId = _correlationId.Value;
            _previousTraceId = _traceId.Value;
            _correlationId.Value = correlationId;
            _traceId.Value = traceId ?? correlationId;
        }

        public void Dispose()
        {
            _correlationId.Value = _previousCorrelationId;
            _traceId.Value = _previousTraceId;
        }
    }
}
