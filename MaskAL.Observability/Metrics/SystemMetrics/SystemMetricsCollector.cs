namespace MaskAL.Observability.Metrics.SystemMetrics;

/// <summary>
/// Sistem metrikleri - CPU, Memory, Event lag.
/// </summary>
public sealed class SystemMetricsCollector
{
    private readonly IMetricCollector _collector;
    private readonly string _serviceName;

    public SystemMetricsCollector(IMetricCollector collector, string serviceName)
    {
        _collector = collector;
        _serviceName = serviceName;
    }

    /// <summary>
    /// CPU kullanımı (0-100).
    /// </summary>
    public void RecordCpuUsage(double percentage)
    {
        _collector.SetGauge("system_cpu_usage_percent", percentage, Tags());
    }

    /// <summary>
    /// Memory kullanımı (bytes).
    /// </summary>
    public void RecordMemoryUsage(long bytes)
    {
        _collector.SetGauge("system_memory_usage_bytes", bytes, Tags());
    }

    /// <summary>
    /// GC collection count.
    /// </summary>
    public void RecordGcCollections(int gen0, int gen1, int gen2)
    {
        _collector.SetGauge("system_gc_collections_gen0", gen0, Tags());
        _collector.SetGauge("system_gc_collections_gen1", gen1, Tags());
        _collector.SetGauge("system_gc_collections_gen2", gen2, Tags());
    }

    /// <summary>
    /// Thread pool durumu.
    /// </summary>
    public void RecordThreadPoolStats(int workerThreads, int completionPortThreads)
    {
        _collector.SetGauge("system_threadpool_worker_threads", workerThreads, Tags());
        _collector.SetGauge("system_threadpool_io_threads", completionPortThreads, Tags());
    }

    /// <summary>
    /// Event queue lag (event-driven systems için).
    /// </summary>
    public void RecordEventLag(string queueName, long lagMs)
    {
        var tags = Tags();
        tags["queue"] = queueName;
        _collector.SetGauge("system_event_lag_ms", lagMs, tags);
    }

    /// <summary>
    /// Aktif bağlantı sayısı.
    /// </summary>
    public void RecordActiveConnections(int count)
    {
        _collector.SetGauge("system_active_connections", count, Tags());
    }

    private Dictionary<string, string> Tags() => new() { ["service"] = _serviceName };

    /// <summary>
    /// Mevcut sistem metriklerini otomatik topla.
    /// </summary>
    public void CollectCurrentMetrics()
    {
        var process = System.Diagnostics.Process.GetCurrentProcess();
        RecordMemoryUsage(process.WorkingSet64);
        RecordGcCollections(
            GC.CollectionCount(0),
            GC.CollectionCount(1),
            GC.CollectionCount(2)
        );

        System.Threading.ThreadPool.GetAvailableThreads(out int worker, out int io);
        RecordThreadPoolStats(worker, io);
    }
}
