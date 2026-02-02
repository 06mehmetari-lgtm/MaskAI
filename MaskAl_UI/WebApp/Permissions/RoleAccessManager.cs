namespace MaskAL.Experience.WebApp.Permissions;
public class RoleAccessManager { 
    public bool CanSeeAIPrediction(string role) => role == "Trader" || role == "Auditor"; 
}
