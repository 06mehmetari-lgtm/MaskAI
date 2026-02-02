namespace MaskAL.Quality.BugBounty.RewardTiers;
public class RewardCalculator {
    public decimal GetReward(string severity) => severity switch {
        "Critical" => 5000.00m,
        "High" => 1000.00m,
        _ => 100.00m
    };
}
