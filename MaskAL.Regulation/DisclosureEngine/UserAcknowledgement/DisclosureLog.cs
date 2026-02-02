namespace MaskAL.Regulation.DisclosureEngine.UserAcknowledgement;
public class DisclosureLog { 
    public string UserId { get; set; } = string.Empty; 
    public string DisclosureId { get; set; } = string.Empty;
    public DateTime AcceptedAt { get; set; } = DateTime.UtcNow; 
    public string Version { get; set; } = "1.0.4"; 
}
