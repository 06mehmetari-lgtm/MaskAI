namespace MaskAL.Observability.Metrics.AIMetrics;

public class AIPerformanceMetrics
{
    public double PredictionConfidence { get; set; }
    public long InferenceLatencyMs { get; set; }
    public double FalsePositiveRate { get; set; }
    public int ActiveModelCount { get; set; }
}
