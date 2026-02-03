namespace MaskAL.Observability.FraudMonitoring.AnomalyDetection;

/// <summary>
/// Anomaly detector - istatistiksel anomali tespiti.
/// </summary>
public sealed class AnomalyDetector : IFraudDetector
{
    private readonly Dictionary<string, UserBaseline> _baselines = new();

    public string DetectorName => "Anomaly";
    public FraudDetectorType Type => FraudDetectorType.AnomalyBased;

    public Task<FraudCheckResult> CheckAsync(FraudCheckContext context, CancellationToken ct = default)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var anomalies = new List<AnomalyFinding>();

        // Get or create user baseline
        var baseline = GetBaseline(context.UserId);

        // Check transaction amount anomaly
        if (context.Transaction != null)
        {
            var amountAnomaly = CheckAmountAnomaly(context.Transaction.Amount, baseline);
            if (amountAnomaly != null) anomalies.Add(amountAnomaly);
        }

        // Check velocity anomaly
        var velocityAnomaly = CheckVelocityAnomaly(context, baseline);
        if (velocityAnomaly != null) anomalies.Add(velocityAnomaly);

        // Check time anomaly
        var timeAnomaly = CheckTimeAnomaly(context.TimestampUtc, baseline);
        if (timeAnomaly != null) anomalies.Add(timeAnomaly);

        sw.Stop();

        var totalScore = anomalies.Sum(a => a.AnomalyScore);
        var riskLevel = totalScore switch
        {
            >= 70 => FraudRiskLevel.Critical,
            >= 50 => FraudRiskLevel.High,
            >= 30 => FraudRiskLevel.Medium,
            _ => FraudRiskLevel.Low
        };

        return Task.FromResult(new FraudCheckResult
        {
            CheckId = context.CheckId,
            IsFraudulent = riskLevel >= FraudRiskLevel.High,
            RiskLevel = riskLevel,
            RiskScore = Math.Min(100, totalScore),
            TriggeredRules = anomalies.Select(a => a.AnomalyType).ToList(),
            RiskFactors = anomalies.Select(a => a.Description).ToList(),
            RecommendedAction = riskLevel >= FraudRiskLevel.High ? FraudAction.Challenge : FraudAction.Allow,
            Explanation = anomalies.Any() ? $"Detected {anomalies.Count} anomalies" : "Normal behavior",
            ProcessingTime = sw.Elapsed
        });
    }

    private AnomalyFinding? CheckAmountAnomaly(decimal amount, UserBaseline baseline)
    {
        var mean = baseline.AvgTransactionAmount;
        var stdDev = baseline.StdDevTransactionAmount;

        if (stdDev == 0) return null;

        var zScore = Math.Abs((double)(amount - mean) / stdDev);

        if (zScore > 3)
        {
            return new AnomalyFinding
            {
                AnomalyType = "AmountAnomaly",
                Description = $"Transaction amount {amount} is {zScore:F1} std devs from mean",
                AnomalyScore = Math.Min(50, zScore * 10),
                ZScore = zScore
            };
        }

        return null;
    }

    private AnomalyFinding? CheckVelocityAnomaly(FraudCheckContext context, UserBaseline baseline)
    {
        // Simulated velocity check
        if (baseline.AvgTransactionsPerDay > 0)
        {
            var currentVelocity = baseline.TodayTransactionCount + 1;
            if (currentVelocity > baseline.AvgTransactionsPerDay * 3)
            {
                return new AnomalyFinding
                {
                    AnomalyType = "VelocityAnomaly",
                    Description = $"Transaction velocity {currentVelocity}/day exceeds normal pattern",
                    AnomalyScore = 30
                };
            }
        }
        return null;
    }

    private AnomalyFinding? CheckTimeAnomaly(DateTime timestamp, UserBaseline baseline)
    {
        var hour = timestamp.ToLocalTime().Hour;
        if (!baseline.ActiveHours.Contains(hour) && baseline.ActiveHours.Count > 0)
        {
            return new AnomalyFinding
            {
                AnomalyType = "TimeAnomaly",
                Description = $"Activity at unusual hour: {hour}:00",
                AnomalyScore = 20
            };
        }
        return null;
    }

    private UserBaseline GetBaseline(string userId)
    {
        if (!_baselines.TryGetValue(userId, out var baseline))
        {
            baseline = new UserBaseline { UserId = userId };
            _baselines[userId] = baseline;
        }
        return baseline;
    }

    public void UpdateBaseline(string userId, decimal transactionAmount, DateTime timestamp)
    {
        var baseline = GetBaseline(userId);
        baseline.TotalTransactions++;
        baseline.AvgTransactionAmount = (baseline.AvgTransactionAmount * (baseline.TotalTransactions - 1) + transactionAmount) / baseline.TotalTransactions;
        baseline.ActiveHours.Add(timestamp.Hour);
    }
}

internal sealed record AnomalyFinding
{
    public string AnomalyType { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public double AnomalyScore { get; init; }
    public double ZScore { get; init; }
}

internal sealed class UserBaseline
{
    public string UserId { get; init; } = string.Empty;
    public int TotalTransactions { get; set; }
    public decimal AvgTransactionAmount { get; set; } = 500;
    public double StdDevTransactionAmount { get; set; } = 200;
    public double AvgTransactionsPerDay { get; set; } = 3;
    public int TodayTransactionCount { get; set; }
    public HashSet<int> ActiveHours { get; } = new() { 9, 10, 11, 12, 13, 14, 15, 16, 17 };
}
