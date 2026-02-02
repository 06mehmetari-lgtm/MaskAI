namespace MaskAL.EventPlatform.ReplayEngine.ReplayPolicies;
public enum ReplayStrategy { Sequential, Parallel, SnapshotBased }
public class ReplayPolicy {
    public ReplayStrategy Strategy { get; set; } = ReplayStrategy.Sequential;
    public DateTime StartFrom { get; set; }
    public bool StopOnFailure { get; set; } = true;
}
