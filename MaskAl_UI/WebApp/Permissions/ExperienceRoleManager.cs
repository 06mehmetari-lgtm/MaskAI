namespace MaskAL.Experience.WebApp.Permissions;
public class ExperienceRoleManager {
    public bool HasTradingAccess(string role) => role == "Trader";
    public bool HasAuditAccess(string role) => role == "Auditor" || role == "Analyst";
}
