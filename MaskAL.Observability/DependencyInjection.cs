using Microsoft.Extensions.DependencyInjection;
using MaskAL.Observability.Logging;
using MaskAL.Observability.Logging.AuditLogs;
using MaskAL.Observability.Metrics;
using MaskAL.Observability.Metrics.AIMetrics;
using MaskAL.Observability.Metrics.BusinessMetrics;
using MaskAL.Observability.Metrics.SystemMetrics;
using MaskAL.Observability.Metrics.SLAMonitoring;
using MaskAL.Observability.Tracing.DistributedTracing;
using MaskAL.Observability.Tracing.TraceCorrelation;
using MaskAL.Observability.SIEMIntegration.LogForwarders;
using MaskAL.Observability.SIEMIntegration.AlertRules;
using MaskAL.Observability.SIEMIntegration.SecurityEventMappers;
using MaskAL.Observability.FraudMonitoring;
using MaskAL.Observability.FraudMonitoring.RuleBasedDetection;
using MaskAL.Observability.FraudMonitoring.AnomalyDetection;
using MaskAL.Observability.FraudMonitoring.BehaviorProfiles;
using MaskAL.Observability.FraudMonitoring.CaseManagement;

namespace MaskAL.Observability;

/// <summary>
/// Observability katmanı DI yapılandırması.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Tüm Observability servislerini ekler.
    /// </summary>
    public static IServiceCollection AddObservabilityServices(this IServiceCollection services, Action<ObservabilityOptions>? configure = null)
    {
        var options = new ObservabilityOptions();
        configure?.Invoke(options);

        // Logging
        services.AddSingleton<ILogSink, ConsoleLogSink>();

        // Metrics
        services.AddSingleton<IMetricCollector, InMemoryMetricCollector>();
        services.AddSingleton(sp => new SystemMetricsCollector(sp.GetRequiredService<IMetricCollector>(), options.ServiceName));
        services.AddSingleton(sp => new BusinessMetricsCollector(sp.GetRequiredService<IMetricCollector>()));
        services.AddSingleton(sp => new AIMetricsCollector(sp.GetRequiredService<IMetricCollector>()));
        services.AddSingleton(sp => new SLAMonitor(sp.GetRequiredService<IMetricCollector>()));

        // Tracing
        services.AddSingleton<ITraceManager, InMemoryTraceManager>();
        services.AddSingleton<TraceCorrelator>();

        // SIEM Integration
        services.AddSingleton<ILogForwarder, ConsoleLogForwarder>();
        services.AddSingleton<SecurityEventMapper>();
        services.AddSingleton<AlertRuleEngine>();

        // Fraud Monitoring
        services.AddSingleton<IFraudDetector, RuleBasedFraudDetector>();
        services.AddSingleton<AnomalyDetector>();
        services.AddSingleton<BehaviorProfileManager>();
        services.AddSingleton<FraudCaseManager>();

        return services;
    }
}

/// <summary>
/// Observability yapılandırma seçenekleri.
/// </summary>
public sealed class ObservabilityOptions
{
    public string ServiceName { get; set; } = "MaskAL";
    public string ServiceVersion { get; set; } = "1.0.0";
    public string Environment { get; set; } = "Development";
    public bool EnableConsoleLogging { get; set; } = true;
    public bool EnableMetrics { get; set; } = true;
    public bool EnableTracing { get; set; } = true;
    public bool EnableFraudMonitoring { get; set; } = true;
}
