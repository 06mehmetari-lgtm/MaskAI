namespace MaskAL.Observability.Tracing.SpanEnrichers;

/// <summary>
/// Span enricher interface - span'lara otomatik metadata ekler.
/// </summary>
public interface ISpanEnricher
{
    string EnricherName { get; }
    void Enrich(ISpanEnrichmentContext context);
}

public interface ISpanEnrichmentContext
{
    void SetTag(string key, string value);
    string OperationName { get; }
    string SpanId { get; }
}

/// <summary>
/// HTTP request enricher.
/// </summary>
public sealed class HttpRequestEnricher : ISpanEnricher
{
    public string EnricherName => "HttpRequest";

    public void Enrich(ISpanEnrichmentContext context)
    {
        // Bu değerler normalde HttpContext'ten gelir
        context.SetTag("http.method", "GET");
        context.SetTag("http.url", context.OperationName);
    }
}

/// <summary>
/// User context enricher.
/// </summary>
public sealed class UserContextEnricher : ISpanEnricher
{
    public string EnricherName => "UserContext";

    public void Enrich(ISpanEnrichmentContext context)
    {
        // Correlation context'ten user bilgisi
        var correlationId = MaskAL.Observability.Logging.ApplicationLogs.CorrelationContext.CorrelationId;
        context.SetTag("correlation_id", correlationId);
    }
}

/// <summary>
/// Service info enricher.
/// </summary>
public sealed class ServiceInfoEnricher : ISpanEnricher
{
    private readonly string _serviceName;
    private readonly string _serviceVersion;
    private readonly string _environment;

    public ServiceInfoEnricher(string serviceName, string serviceVersion, string environment)
    {
        _serviceName = serviceName;
        _serviceVersion = serviceVersion;
        _environment = environment;
    }

    public string EnricherName => "ServiceInfo";

    public void Enrich(ISpanEnrichmentContext context)
    {
        context.SetTag("service.name", _serviceName);
        context.SetTag("service.version", _serviceVersion);
        context.SetTag("deployment.environment", _environment);
    }
}
