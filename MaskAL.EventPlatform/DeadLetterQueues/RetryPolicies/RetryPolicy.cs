namespace MaskAL.EventPlatform.DeadLetterQueues.RetryPolicies;
public class RetryPolicy {
    public int MaxRetryCount { get; set; } = 3;
    public TimeSpan BackoffInterval { get; set; } = TimeSpan.FromSeconds(5);
    public bool MoveToDlqOnFailure { get; set; } = true;
}
