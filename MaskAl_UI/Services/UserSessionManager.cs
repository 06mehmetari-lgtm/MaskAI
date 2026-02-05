namespace MaskAl_UI.Services;

public static class UserSessionManager
{
    // In a real app, this would be a Dictionary<string, string> in Redis or DB mapping UserId -> SessionId
    // For this single-user demo, a static property works.
    public static string? AdminCurrentSessionId { get; set; }
}
