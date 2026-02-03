using System.Text.RegularExpressions;

namespace MaskAL.Observability.FraudMonitoring.RuleBasedDetection;

/// <summary>
/// Fraud rule - kural tabanlı dolandırıcılık tespiti.
/// </summary>
public sealed class FraudRule
{
    public string RuleId { get; init; } = string.Empty;
    public string RuleName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool IsEnabled { get; init; } = true;
    public FraudRiskLevel RiskLevel { get; init; } = FraudRiskLevel.High;
    public double RiskScoreContribution { get; init; } = 25;
    public FraudRuleType Type { get; init; }
    public string? Pattern { get; init; }
    public decimal? ThresholdAmount { get; init; }
    public int? ThresholdCount { get; init; }
    public TimeSpan? ThresholdWindow { get; init; }
}

public enum FraudRuleType
{
    HighValueTransaction = 0,
    HighFrequencyTrading = 1,
    UnusualLocation = 2,
    NewDeviceHighValue = 3,
    RapidWithdrawals = 4,
    SuspiciousDestination = 5,
    VelocityCheck = 6
}

/// <summary>
/// Rule-based fraud detector.
/// </summary>
public sealed class RuleBasedFraudDetector : IFraudDetector
{
    private readonly List<FraudRule> _rules;

    public string DetectorName => "RuleBased";
    public FraudDetectorType Type => FraudDetectorType.RuleBased;

    public RuleBasedFraudDetector(IEnumerable<FraudRule>? rules = null)
    {
        _rules = (rules ?? GetDefaultRules()).ToList();
    }

    public Task<FraudCheckResult> CheckAsync(FraudCheckContext context, CancellationToken ct = default)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var triggeredRules = new List<string>();
        var riskFactors = new List<string>();
        double totalScore = 0;

        foreach (var rule in _rules.Where(r => r.IsEnabled))
        {
            if (EvaluateRule(rule, context, out var reason))
            {
                triggeredRules.Add(rule.RuleId);
                riskFactors.Add(reason);
                totalScore += rule.RiskScoreContribution;
            }
        }

        sw.Stop();

        var riskLevel = totalScore switch
        {
            >= 75 => FraudRiskLevel.Critical,
            >= 50 => FraudRiskLevel.High,
            >= 25 => FraudRiskLevel.Medium,
            _ => FraudRiskLevel.Low
        };

        var action = riskLevel switch
        {
            FraudRiskLevel.Critical => FraudAction.Block,
            FraudRiskLevel.High => FraudAction.Challenge,
            FraudRiskLevel.Medium => FraudAction.Review,
            _ => FraudAction.Allow
        };

        return Task.FromResult(new FraudCheckResult
        {
            CheckId = context.CheckId,
            IsFraudulent = riskLevel >= FraudRiskLevel.High,
            RiskLevel = riskLevel,
            RiskScore = Math.Min(100, totalScore),
            TriggeredRules = triggeredRules,
            RiskFactors = riskFactors,
            RecommendedAction = action,
            ProcessingTime = sw.Elapsed
        });
    }

    private bool EvaluateRule(FraudRule rule, FraudCheckContext context, out string reason)
    {
        reason = string.Empty;

        return rule.Type switch
        {
            FraudRuleType.HighValueTransaction => EvaluateHighValue(rule, context, out reason),
            FraudRuleType.UnusualLocation => EvaluateUnusualLocation(rule, context, out reason),
            FraudRuleType.NewDeviceHighValue => EvaluateNewDevice(rule, context, out reason),
            _ => false
        };
    }

    private bool EvaluateHighValue(FraudRule rule, FraudCheckContext context, out string reason)
    {
        reason = string.Empty;
        if (context.Transaction?.Amount > rule.ThresholdAmount)
        {
            reason = $"High value transaction: {context.Transaction.Amount} > threshold {rule.ThresholdAmount}";
            return true;
        }
        return false;
    }

    private bool EvaluateUnusualLocation(FraudRule rule, FraudCheckContext context, out string reason)
    {
        reason = string.Empty;
        if (context.Login?.IsNewLocation == true)
        {
            reason = $"Login from new location: {context.Login.Location}";
            return true;
        }
        return false;
    }

    private bool EvaluateNewDevice(FraudRule rule, FraudCheckContext context, out string reason)
    {
        reason = string.Empty;
        if (context.Login?.IsNewDevice == true && context.Transaction?.Amount > 1000)
        {
            reason = $"High value transaction from new device";
            return true;
        }
        return false;
    }

    private static IEnumerable<FraudRule> GetDefaultRules()
    {
        yield return new FraudRule { RuleId = "HVT001", RuleName = "High Value Transaction", Type = FraudRuleType.HighValueTransaction, ThresholdAmount = 10000, RiskScoreContribution = 30 };
        yield return new FraudRule { RuleId = "UL001", RuleName = "Unusual Location", Type = FraudRuleType.UnusualLocation, RiskScoreContribution = 25 };
        yield return new FraudRule { RuleId = "ND001", RuleName = "New Device High Value", Type = FraudRuleType.NewDeviceHighValue, ThresholdAmount = 1000, RiskScoreContribution = 35 };
    }
}
