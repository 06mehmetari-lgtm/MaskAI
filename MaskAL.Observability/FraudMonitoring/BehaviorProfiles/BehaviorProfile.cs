namespace MaskAL.Observability.FraudMonitoring.BehaviorProfiles;

/// <summary>
/// User behavior profile - kullanıcı davranış profili.
/// </summary>
public sealed class BehaviorProfile
{
    public string UserId { get; init; } = string.Empty;
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public DateTime LastUpdatedUtc { get; set; } = DateTime.UtcNow;

    // Transaction patterns
    public decimal AvgTransactionAmount { get; set; }
    public decimal MaxTransactionAmount { get; set; }
    public int AvgTransactionsPerDay { get; set; }
    public IList<string> CommonSymbols { get; set; } = new List<string>();

    // Time patterns
    public ISet<int> ActiveHours { get; set; } = new HashSet<int>();
    public ISet<DayOfWeek> ActiveDays { get; set; } = new HashSet<DayOfWeek>();

    // Device patterns
    public IList<string> KnownDevices { get; set; } = new List<string>();
    public IList<string> KnownIpRanges { get; set; } = new List<string>();
    public IList<string> KnownLocations { get; set; } = new List<string>();

    // Risk indicators
    public int TotalTransactions { get; set; }
    public int FraudAlertsTriggered { get; set; }
    public int FalsePositives { get; set; }
    public double TrustScore { get; set; } = 50; // 0-100

    public double CalculateTrustScore()
    {
        var baseScore = 50.0;

        // More transactions = more trust (up to a point)
        baseScore += Math.Min(20, TotalTransactions * 0.1);

        // Fraud alerts reduce trust
        baseScore -= FraudAlertsTriggered * 5;

        // False positives increase trust
        baseScore += FalsePositives * 2;

        TrustScore = Math.Max(0, Math.Min(100, baseScore));
        return TrustScore;
    }
}

/// <summary>
/// Behavior profile manager.
/// </summary>
public sealed class BehaviorProfileManager
{
    private readonly Dictionary<string, BehaviorProfile> _profiles = new();

    public BehaviorProfile GetOrCreate(string userId)
    {
        if (!_profiles.TryGetValue(userId, out var profile))
        {
            profile = new BehaviorProfile { UserId = userId };
            _profiles[userId] = profile;
        }
        return profile;
    }

    public void UpdateFromTransaction(string userId, decimal amount, string? symbol, DateTime timestamp)
    {
        var profile = GetOrCreate(userId);
        profile.TotalTransactions++;
        profile.LastUpdatedUtc = DateTime.UtcNow;

        // Update averages
        profile.AvgTransactionAmount = (profile.AvgTransactionAmount * (profile.TotalTransactions - 1) + amount) / profile.TotalTransactions;
        if (amount > profile.MaxTransactionAmount) profile.MaxTransactionAmount = amount;

        // Update patterns
        profile.ActiveHours.Add(timestamp.Hour);
        profile.ActiveDays.Add(timestamp.DayOfWeek);
        if (!string.IsNullOrEmpty(symbol) && !profile.CommonSymbols.Contains(symbol))
            profile.CommonSymbols.Add(symbol);

        profile.CalculateTrustScore();
    }

    public void UpdateFromLogin(string userId, string? ipAddress, string? deviceFingerprint, string? location)
    {
        var profile = GetOrCreate(userId);
        profile.LastUpdatedUtc = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(deviceFingerprint) && !profile.KnownDevices.Contains(deviceFingerprint))
            profile.KnownDevices.Add(deviceFingerprint);

        if (!string.IsNullOrEmpty(location) && !profile.KnownLocations.Contains(location))
            profile.KnownLocations.Add(location);

        if (!string.IsNullOrEmpty(ipAddress))
        {
            var ipRange = GetIpRange(ipAddress);
            if (!profile.KnownIpRanges.Contains(ipRange))
                profile.KnownIpRanges.Add(ipRange);
        }
    }

    public void RecordFraudAlert(string userId)
    {
        var profile = GetOrCreate(userId);
        profile.FraudAlertsTriggered++;
        profile.CalculateTrustScore();
    }

    public void RecordFalsePositive(string userId)
    {
        var profile = GetOrCreate(userId);
        profile.FalsePositives++;
        profile.CalculateTrustScore();
    }

    private static string GetIpRange(string ip)
    {
        var parts = ip.Split('.');
        return parts.Length >= 3 ? $"{parts[0]}.{parts[1]}.{parts[2]}.0/24" : ip;
    }
}
