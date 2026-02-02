namespace MaskAL.Experience.RealTimeWebSocketHub.AccessControl;

public class SubscriptionGuard {
    public bool IsAuthorized(string userId, string streamName) => true;
}
