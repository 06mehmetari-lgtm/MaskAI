namespace MaskAL.Operations.SLA.BreachTracking;
public class SLATracker {
    public bool CheckViolation(DateTime startTime, DateTime endTime, TimeSpan limit) {
        return (endTime - startTime) > limit;
    }
}
