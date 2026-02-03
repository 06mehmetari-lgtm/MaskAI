namespace MaskAL.Observability.Metrics;

/// <summary>
/// Metric collector interface - Prometheus/OpenTelemetry compatible.
/// </summary>
public interface IMetricCollector
{
    string CollectorName { get; }

    /// <summary>
    /// Counter - sadece artan değerler.
    /// </summary>
    void IncrementCounter(string name, double value = 1, IDictionary<string, string>? tags = null);

    /// <summary>
    /// Gauge - anlık değer (artabilir/azalabilir).
    /// </summary>
    void SetGauge(string name, double value, IDictionary<string, string>? tags = null);

    /// <summary>
    /// Histogram - dağılım ölçümü.
    /// </summary>
    void RecordHistogram(string name, double value, IDictionary<string, string>? tags = null);

    /// <summary>
    /// Timer - süre ölçümü için histogram.
    /// </summary>
    IDisposable StartTimer(string name, IDictionary<string, string>? tags = null);
}

/// <summary>
/// In-memory metric collector - development/testing için.
/// </summary>
public sealed class InMemoryMetricCollector : IMetricCollector
{
    public string CollectorName => "InMemory";
    private readonly Dictionary<string, List<MetricDataPoint>> _metrics = new();

    public void IncrementCounter(string name, double value = 1, IDictionary<string, string>? tags = null)
    {
        AddDataPoint(name, MetricType.Counter, value, tags);
    }

    public void SetGauge(string name, double value, IDictionary<string, string>? tags = null)
    {
        AddDataPoint(name, MetricType.Gauge, value, tags);
    }

    public void RecordHistogram(string name, double value, IDictionary<string, string>? tags = null)
    {
        AddDataPoint(name, MetricType.Histogram, value, tags);
    }

    public IDisposable StartTimer(string name, IDictionary<string, string>? tags = null)
    {
        return new TimerScope(this, name, tags);
    }

    private void AddDataPoint(string name, MetricType type, double value, IDictionary<string, string>? tags)
    {
        lock (_metrics)
        {
            if (!_metrics.ContainsKey(name)) _metrics[name] = new List<MetricDataPoint>();
            _metrics[name].Add(new MetricDataPoint(type, value, tags, DateTime.UtcNow));
        }
    }

    public IReadOnlyDictionary<string, List<MetricDataPoint>> GetMetrics() => _metrics;

    private sealed class TimerScope : IDisposable
    {
        private readonly InMemoryMetricCollector _collector;
        private readonly string _name;
        private readonly IDictionary<string, string>? _tags;
        private readonly System.Diagnostics.Stopwatch _sw;

        public TimerScope(InMemoryMetricCollector collector, string name, IDictionary<string, string>? tags)
        {
            _collector = collector;
            _name = name;
            _tags = tags;
            _sw = System.Diagnostics.Stopwatch.StartNew();
        }

        public void Dispose()
        {
            _sw.Stop();
            _collector.RecordHistogram(_name, _sw.ElapsedMilliseconds, _tags);
        }
    }
}

public enum MetricType { Counter, Gauge, Histogram }

public sealed record MetricDataPoint(MetricType Type, double Value, IDictionary<string, string>? Tags, DateTime TimestampUtc);
