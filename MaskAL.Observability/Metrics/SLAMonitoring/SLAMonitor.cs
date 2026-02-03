namespace MaskAL.Observability.Metrics.SLAMonitoring;

/// <summary>
/// SLA monitoring - availability, latency, error rate tracking.
/// </summary>
public sealed class SLAMonitor
{
    private readonly IMetricCollector _collector;
    private readonly Dictionary<string, SLADefinition> _slaDefinitions;

    public SLAMonitor(IMetricCollector collector, IEnumerable<SLADefinition>? definitions = null)
    {
        _collector = collector;
        _slaDefinitions = (definitions ?? GetDefaultSLAs()).ToDictionary(x => x.Name);
    }

    /// <summary>
    /// Request latency kaydı.
    /// </summary>
    public void RecordLatency(string serviceName, long latencyMs)
    {
        _collector.RecordHistogram("sla_latency_ms", latencyMs, new Dictionary<string, string>
        {
            ["service"] = serviceName
        });

        // SLA ihlali kontrolü
        if (_slaDefinitions.TryGetValue(serviceName, out var sla) && latencyMs > sla.MaxLatencyMs)
        {
            _collector.IncrementCounter("sla_violations_total", 1, new Dictionary<string, string>
            {
                ["service"] = serviceName,
                ["violation_type"] = "latency"
            });
        }
    }

    /// <summary>
    /// Availability kaydı (uptime).
    /// </summary>
    public void RecordAvailability(string serviceName, bool isAvailable)
    {
        _collector.SetGauge("sla_availability", isAvailable ? 1 : 0, new Dictionary<string, string>
        {
            ["service"] = serviceName
        });
    }

    /// <summary>
    /// Error rate kaydı.
    /// </summary>
    public void RecordRequest(string serviceName, bool isSuccess)
    {
        var status = isSuccess ? "success" : "error";
        _collector.IncrementCounter("sla_requests_total", 1, new Dictionary<string, string>
        {
            ["service"] = serviceName,
            ["status"] = status
        });

        if (!isSuccess)
        {
            _collector.IncrementCounter("sla_errors_total", 1, new Dictionary<string, string>
            {
                ["service"] = serviceName
            });
        }
    }

    /// <summary>
    /// SLA ihlali meydana geldi.
    /// </summary>
    public void RecordSLAViolation(string serviceName, string violationType, string? details = null)
    {
        _collector.IncrementCounter("sla_violations_total", 1, new Dictionary<string, string>
        {
            ["service"] = serviceName,
            ["violation_type"] = violationType
        });
    }

    /// <summary>
    /// SLA compliance percentage.
    /// </summary>
    public void RecordCompliancePercentage(string serviceName, double percentage)
    {
        _collector.SetGauge("sla_compliance_percent", percentage, new Dictionary<string, string>
        {
            ["service"] = serviceName
        });
    }

    private static IEnumerable<SLADefinition> GetDefaultSLAs()
    {
        yield return new SLADefinition { Name = "api", MaxLatencyMs = 200, MinAvailabilityPercent = 99.9 };
        yield return new SLADefinition { Name = "trading", MaxLatencyMs = 50, MinAvailabilityPercent = 99.99 };
        yield return new SLADefinition { Name = "analytics", MaxLatencyMs = 5000, MinAvailabilityPercent = 99.0 };
    }
}

public sealed record SLADefinition
{
    public string Name { get; init; } = string.Empty;
    public long MaxLatencyMs { get; init; }
    public double MinAvailabilityPercent { get; init; }
    public double MaxErrorRatePercent { get; init; } = 1.0;
}
