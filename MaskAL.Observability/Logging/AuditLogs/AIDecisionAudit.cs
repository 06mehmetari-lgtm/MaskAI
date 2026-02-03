using System.Security.Cryptography;
using System.Text;

namespace MaskAL.Observability.Logging.AuditLogs;

/// <summary>
/// AI Decision Audit - AI kararlarının açıklanabilirliği.
/// 
/// AI ACT GEREKSİNİMİ: Her AI kararının neden'i saklanmalı.
/// "Right to explanation" için kritik.
/// </summary>
public sealed record AIDecisionAudit : IAuditLog
{
    public string AuditId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
    public AuditCategory Category => AuditCategory.AIDecision;
    public string Action { get; init; } = string.Empty;
    public string? ActorId { get; init; }
    public string? ActorType { get; init; } = "AIModel";
    public string? IpAddress { get; init; }
    public bool IsSuccess { get; init; } = true;
    public string? FailureReason { get; init; }

    // AI Decision specific - CRITICAL FOR EXPLAINABILITY
    /// <summary>
    /// Karar tanımlayıcı - bu kararı unique olarak tanımlar.
    /// </summary>
    public string DecisionId { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Kullanılan model versiyonu.
    /// </summary>
    public string ModelVersion { get; init; } = string.Empty;

    /// <summary>
    /// Model adı.
    /// </summary>
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// Karar türü.
    /// </summary>
    public AIDecisionType DecisionType { get; init; }

    /// <summary>
    /// Model girdi özelliklerinin hash'i - reproducibility için.
    /// </summary>
    public string InputFeaturesHash { get; init; } = string.Empty;

    /// <summary>
    /// Açıklama referansı - detaylı explanation'a link.
    /// </summary>
    public string? ExplanationRef { get; init; }

    /// <summary>
    /// Model confidence score (0-1).
    /// </summary>
    public double ConfidenceScore { get; init; }

    /// <summary>
    /// Kararın sonucu - BUY, SELL, HOLD, ALERT, etc.
    /// </summary>
    public string DecisionOutcome { get; init; } = string.Empty;

    /// <summary>
    /// Kararı etkileyen ana faktörler (top 5).
    /// </summary>
    public IReadOnlyList<string> TopInfluencingFactors { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Human override yapıldı mı?
    /// </summary>
    public bool WasOverridden { get; init; }

    /// <summary>
    /// Override sebebi.
    /// </summary>
    public string? OverrideReason { get; init; }

    /// <summary>
    /// Kararın uygulandığı entity (user, trade, etc.)
    /// </summary>
    public string? TargetEntityId { get; init; }

    /// <summary>
    /// Model inference süresi (ms).
    /// </summary>
    public long InferenceTimeMs { get; init; }

    private string? _integrityHash;
    public string IntegrityHash => _integrityHash ??= ComputeHash();

    private string ComputeHash()
    {
        var data = $"{AuditId}|{DecisionId}|{TimestampUtc:O}|{ModelVersion}|{InputFeaturesHash}|{DecisionOutcome}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(bytes);
    }
}

public enum AIDecisionType
{
    TradingSignal = 0,
    FraudAlert = 1,
    RiskAssessment = 2,
    PricePredi = 3,
    SentimentAnalysis = 4,
    AnomalyDetection = 5,
    UserScoring = 6,
    ContentModeration = 7
}
