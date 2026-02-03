namespace MaskAL.Observability.FraudMonitoring;

/// <summary>
/// Fraud detector interface - dolandırıcılık tespit motoru.
/// </summary>
public interface IFraudDetector
{
    string DetectorName { get; }
    FraudDetectorType Type { get; }
    Task<FraudCheckResult> CheckAsync(FraudCheckContext context, CancellationToken ct = default);
}

public enum FraudDetectorType
{
    RuleBased = 0,
    AnomalyBased = 1,
    MLBased = 2,
    BehaviorBased = 3,
    Hybrid = 4
}

/// <summary>
/// Fraud check context - kontrol edilecek işlem bilgileri.
/// </summary>
public sealed record FraudCheckContext
{
    public string CheckId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string UserId { get; init; } = string.Empty;
    public string? SessionId { get; init; }
    public string? IpAddress { get; init; }
    public string? DeviceFingerprint { get; init; }
    public TransactionInfo? Transaction { get; init; }
    public LoginInfo? Login { get; init; }
    public IDictionary<string, object>? CustomData { get; init; }
}

public sealed record TransactionInfo
{
    public string TransactionId { get; init; } = string.Empty;
    public string TransactionType { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public string? Symbol { get; init; }
    public string? DestinationAddress { get; init; }
}

public sealed record LoginInfo
{
    public string? Location { get; init; }
    public string? DeviceType { get; init; }
    public bool IsNewDevice { get; init; }
    public bool IsNewLocation { get; init; }
    public DateTime? LastLoginUtc { get; init; }
}

/// <summary>
/// Fraud check result.
/// </summary>
public sealed record FraudCheckResult
{
    public string CheckId { get; init; } = string.Empty;
    public bool IsFraudulent { get; init; }
    public FraudRiskLevel RiskLevel { get; init; }
    public double RiskScore { get; init; } // 0-100
    public IReadOnlyList<string> TriggeredRules { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> RiskFactors { get; init; } = Array.Empty<string>();
    public FraudAction RecommendedAction { get; init; }
    public string? Explanation { get; init; }
    public TimeSpan ProcessingTime { get; init; }

    public static FraudCheckResult Safe(string checkId) => new()
    {
        CheckId = checkId,
        IsFraudulent = false,
        RiskLevel = FraudRiskLevel.Low,
        RiskScore = 0,
        RecommendedAction = FraudAction.Allow
    };
}

public enum FraudRiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum FraudAction
{
    Allow = 0,
    Review = 1,
    Challenge = 2,  // MFA, CAPTCHA
    Block = 3,
    Alert = 4
}
