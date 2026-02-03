namespace MaskAL.Observability.Tracing.TraceCorrelation;

/// <summary>
/// Cross-service trace correlation.
/// W3C Trace Context standardı ile uyumlu.
/// </summary>
public sealed class TraceCorrelator
{
    private readonly DistributedTracing.ITraceManager _traceManager;

    public TraceCorrelator(DistributedTracing.ITraceManager traceManager)
    {
        _traceManager = traceManager;
    }

    /// <summary>
    /// Outgoing request için trace context'i header'lara ekle.
    /// </summary>
    public void InjectTraceContext(IDictionary<string, string> headers)
    {
        _traceManager.InjectContext(headers);

        // W3C Baggage standardı
        var baggage = Logging.ApplicationLogs.CorrelationContext.Baggage;
        if (baggage.Any())
        {
            headers["baggage"] = string.Join(",", baggage.Select(kv => $"{kv.Key}={kv.Value}"));
        }
    }

    /// <summary>
    /// Incoming request'ten trace context'i çıkar.
    /// </summary>
    public DistributedTracing.ISpan? ExtractTraceContext(IDictionary<string, string> headers)
    {
        var span = _traceManager.ExtractContext(headers);

        // Baggage extraction
        if (headers.TryGetValue("baggage", out var baggageHeader))
        {
            foreach (var item in baggageHeader.Split(','))
            {
                var parts = item.Split('=');
                if (parts.Length == 2)
                {
                    Logging.ApplicationLogs.CorrelationContext.Baggage[parts[0].Trim()] = parts[1].Trim();
                }
            }
        }

        return span;
    }

    /// <summary>
    /// Correlation ID'yi trace ve log context'e senkronize et.
    /// </summary>
    public void SynchronizeCorrelation()
    {
        var currentSpan = _traceManager.CurrentSpan;
        if (currentSpan != null)
        {
            Logging.ApplicationLogs.CorrelationContext.TraceId = currentSpan.TraceId;
        }
    }
}
