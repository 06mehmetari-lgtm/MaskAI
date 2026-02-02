namespace MaskAL.Experience.RealTimeWebSocketHub;
public class MaskALHubServer {
    public string HubName => "ExperienceRealTimeHub";
    public string Protocol => "WebSocket/WSS";
    public bool EnableCompression => true;
}
