namespace MaskAL.Observability.Metrics.AIMetrics;

/// <summary>
/// AI/ML model metrikleri.
/// </summary>
public sealed class AIMetricsCollector
{
    private readonly IMetricCollector _collector;

    public AIMetricsCollector(IMetricCollector collector)
    {
        _collector = collector;
    }

    /// <summary>
    /// Model inference süresi.
    /// </summary>
    public IDisposable TrackInference(string modelName, string modelVersion)
    {
        return _collector.StartTimer("ai_inference_duration_ms", new Dictionary<string, string>
        {
            ["model_name"] = modelName,
            ["model_version"] = modelVersion
        });
    }

    /// <summary>
    /// Prediction confidence score.
    /// </summary>
    public void RecordConfidenceScore(string modelName, double confidence)
    {
        _collector.RecordHistogram("ai_prediction_confidence", confidence, new Dictionary<string, string>
        {
            ["model_name"] = modelName
        });
    }

    /// <summary>
    /// Prediction count.
    /// </summary>
    public void IncrementPredictionCount(string modelName, string outcomeType)
    {
        _collector.IncrementCounter("ai_predictions_total", 1, new Dictionary<string, string>
        {
            ["model_name"] = modelName,
            ["outcome_type"] = outcomeType
        });
    }

    /// <summary>
    /// False positive rate (fraud detection için).
    /// </summary>
    public void RecordFalsePositiveRate(string modelName, double rate)
    {
        _collector.SetGauge("ai_false_positive_rate", rate, new Dictionary<string, string>
        {
            ["model_name"] = modelName
        });
    }

    /// <summary>
    /// Model accuracy.
    /// </summary>
    public void RecordModelAccuracy(string modelName, double accuracy)
    {
        _collector.SetGauge("ai_model_accuracy", accuracy, new Dictionary<string, string>
        {
            ["model_name"] = modelName
        });
    }

    /// <summary>
    /// Aktif model sayısı.
    /// </summary>
    public void RecordActiveModels(int count)
    {
        _collector.SetGauge("ai_active_models", count, null);
    }

    /// <summary>
    /// Model error count.
    /// </summary>
    public void IncrementModelError(string modelName, string errorType)
    {
        _collector.IncrementCounter("ai_model_errors_total", 1, new Dictionary<string, string>
        {
            ["model_name"] = modelName,
            ["error_type"] = errorType
        });
    }

    /// <summary>
    /// Human override count (AI kararı insan tarafından değiştirildi).
    /// </summary>
    public void IncrementHumanOverride(string modelName, string reason)
    {
        _collector.IncrementCounter("ai_human_overrides_total", 1, new Dictionary<string, string>
        {
            ["model_name"] = modelName,
            ["reason"] = reason
        });
    }

    /// <summary>
    /// Feature drift detection.
    /// </summary>
    public void RecordFeatureDrift(string modelName, string featureName, double driftScore)
    {
        _collector.SetGauge("ai_feature_drift", driftScore, new Dictionary<string, string>
        {
            ["model_name"] = modelName,
            ["feature_name"] = featureName
        });
    }
}

/// <summary>
/// Legacy class for backward compatibility.
/// </summary>
public class AIPerformanceMetrics
{
    public double PredictionConfidence { get; set; }
    public long InferenceLatencyMs { get; set; }
    public double FalsePositiveRate { get; set; }
    public int ActiveModelCount { get; set; }
}
