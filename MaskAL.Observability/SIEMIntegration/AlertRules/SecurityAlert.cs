namespace MaskAL.Observability.SIEMIntegration.AlertRules;

/// <summary>
/// Security alert - güvenlik uyarı modeli.
/// </summary>
public sealed record SecurityAlert
{
    public string AlertId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public AlertSeverity Severity { get; init; }
    public AlertType Type { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? SourceIp { get; init; }
    public string? UserId { get; init; }
    public string? AffectedResource { get; init; }
    public IReadOnlyList<string> Indicators { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> RecommendedActions { get; init; } = Array.Empty<string>();
    public AlertStatus Status { get; init; } = AlertStatus.New;
    public string? AssignedTo { get; init; }
    public DateTime? AcknowledgedAt { get; init; }
    public DateTime? ResolvedAt { get; init; }
}

public enum AlertSeverity
{
    Info = 0,
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum AlertType
{
    BruteForce = 0,
    TokenAbuse = 1,
    SuspiciousTrading = 2,
    DataExfiltration = 3,
    PrivilegeEscalation = 4,
    AnomalousAccess = 5,
    MalwareDetected = 6,
    PolicyViolation = 7
}

public enum AlertStatus
{
    New = 0,
    Acknowledged = 1,
    InProgress = 2,
    Resolved = 3,
    FalsePositive = 4
}

/// <summary>
/// Alert rule - otomatik alert üretimi için kural.
/// </summary>
public sealed record AlertRule
{
    public string RuleId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool IsEnabled { get; init; } = true;
    public AlertSeverity DefaultSeverity { get; init; }
    public AlertType AlertType { get; init; }
    public string? ConditionExpression { get; init; }
    public int ThresholdCount { get; init; }
    public TimeSpan ThresholdWindow { get; init; }
    public IReadOnlyList<string> NotifyChannels { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Alert rule engine.
/// </summary>
public sealed class AlertRuleEngine
{
    private readonly List<AlertRule> _rules;
    private readonly List<SecurityAlert> _firedAlerts = new();

    public AlertRuleEngine(IEnumerable<AlertRule>? rules = null)
    {
        _rules = (rules ?? GetDefaultRules()).ToList();
    }

    public SecurityAlert? Evaluate(LogForwarders.SecurityLogEntry entry)
    {
        foreach (var rule in _rules.Where(r => r.IsEnabled))
        {
            if (MatchesRule(entry, rule))
            {
                var alert = CreateAlert(entry, rule);
                _firedAlerts.Add(alert);
                return alert;
            }
        }
        return null;
    }

    private bool MatchesRule(LogForwarders.SecurityLogEntry entry, AlertRule rule)
    {
        // Basit matching - gerçek uygulamada expression parser kullanılır
        return entry.EventType.Contains(rule.AlertType.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private SecurityAlert CreateAlert(LogForwarders.SecurityLogEntry entry, AlertRule rule)
    {
        return new SecurityAlert
        {
            Severity = rule.DefaultSeverity,
            Type = rule.AlertType,
            Title = rule.Name,
            Description = entry.Description ?? rule.Description,
            SourceIp = entry.SourceIp,
            UserId = entry.UserId,
            RecommendedActions = GetRecommendedActions(rule.AlertType)
        };
    }

    private static IReadOnlyList<string> GetRecommendedActions(AlertType type)
    {
        return type switch
        {
            AlertType.BruteForce => ["Block IP", "Reset password", "Enable MFA"],
            AlertType.TokenAbuse => ["Revoke token", "Force re-authentication"],
            AlertType.SuspiciousTrading => ["Freeze account", "Review transactions"],
            _ => ["Investigate", "Document findings"]
        };
    }

    private static IEnumerable<AlertRule> GetDefaultRules()
    {
        yield return new AlertRule { RuleId = "BF001", Name = "Brute Force Attack", AlertType = AlertType.BruteForce, DefaultSeverity = AlertSeverity.High, ThresholdCount = 5, ThresholdWindow = TimeSpan.FromMinutes(5) };
        yield return new AlertRule { RuleId = "TA001", Name = "Token Abuse Detected", AlertType = AlertType.TokenAbuse, DefaultSeverity = AlertSeverity.Critical };
    }

    public IReadOnlyList<SecurityAlert> GetFiredAlerts() => _firedAlerts;
}
