namespace MaskAL.EventPlatform.KafkaTopics.AIEvents;

public static class AITopics
{
    // AI'ın "AL" veya "SAT" sinyali ürettiği kanal
    public const string SignalGenerated = "maskal.ai.signal.generated";

    // Modelin yeniden eğitilmesi gerektiğini söyleyen kanal
    public const string ModelRetrainingRequired = "maskal.ai.model.drift.detected";

    // Anomali (Manipülasyon) alarmları
    public const string AnomalyDetected = "maskal.ai.security.anomaly";
}