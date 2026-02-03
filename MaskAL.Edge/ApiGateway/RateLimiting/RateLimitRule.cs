namespace MaskAL.Edge.ApiGateway.RateLimiting;

/// <summary>
/// Rate limit kuralı - client tipi bazlı istek limitleri.
/// </summary>
public sealed class RateLimitRule
{
    public string RuleId { get; init; } = string.Empty;
    public string ClientType { get; init; } = "default";
    public int RequestsPerMinute { get; init; } = 60;
    public int RequestsPerHour { get; init; } = 1000;
    public int BurstAllowance { get; init; } = 10;
    public bool IsHardLimit { get; init; } = true;
    public TimeSpan TimeWindow { get; init; } = TimeSpan.FromMinutes(1);
    public bool IsEnabled { get; init; } = true;
    public IReadOnlyList<string>? ApplicableRoutes { get; init; }
    public int Priority { get; init; } = 100;
}

public sealed class RateLimitResult
{
    public bool IsAllowed { get; init; }
    public int CurrentCount { get; init; }
    public int Limit { get; init; }
    public int Remaining { get; init; }
    public TimeSpan RetryAfter { get; init; }
    public static RateLimitResult Allow(int current, int limit) => new() { IsAllowed = true, CurrentCount = current, Limit = limit, Remaining = limit - current };
    public static RateLimitResult Exceeded(int limit, TimeSpan retry) => new() { IsAllowed = false, Limit = limit, Remaining = 0, RetryAfter = retry };
}

public interface IRateLimitPolicy
{
    string PolicyName { get; }
    RateLimitRule? GetRule(string clientType, string route);
    RateLimitResult CheckLimit(string clientId, RateLimitRule rule, int currentCount);
}

public sealed class DefaultRateLimitPolicy : IRateLimitPolicy
{
    private readonly List<RateLimitRule> _rules;
    public string PolicyName => "Default";

    public DefaultRateLimitPolicy(IEnumerable<RateLimitRule>? rules = null)
    {
        _rules = (rules ?? GetDefaultRules()).OrderByDescending(r => r.Priority).ToList();
    }

    public RateLimitRule? GetRule(string clientType, string route)
    {
        return _rules.FirstOrDefault(r => r.IsEnabled && (r.ClientType == clientType || r.ClientType == "default"));
    }

    public RateLimitResult CheckLimit(string clientId, RateLimitRule rule, int currentCount)
    {
        var effectiveLimit = rule.RequestsPerMinute + (currentCount < rule.BurstAllowance ? rule.BurstAllowance : 0);
        return currentCount < effectiveLimit
            ? RateLimitResult.Allow(currentCount + 1, effectiveLimit)
            : RateLimitResult.Exceeded(rule.RequestsPerMinute, rule.TimeWindow);
    }

    private static IEnumerable<RateLimitRule> GetDefaultRules()
    {
        yield return new RateLimitRule { RuleId = "premium", ClientType = "premium", RequestsPerMinute = 300, BurstAllowance = 50, Priority = 200 };
        yield return new RateLimitRule { RuleId = "default", ClientType = "default", RequestsPerMinute = 60, BurstAllowance = 10, Priority = 100 };
    }
}
