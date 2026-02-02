namespace MaskAL.Regulation.DisclosureEngine.UserAcknowledgement;
public class UserAcknowledgement { 
    public string UserId { get; set; } = string.Empty; 
    public DateTime AcceptedAt { get; set; } = DateTime.UtcNow; 
    public string DocumentVersion { get; set; } = "1.0"; 
}
