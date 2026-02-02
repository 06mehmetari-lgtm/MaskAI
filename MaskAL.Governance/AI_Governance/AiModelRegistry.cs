namespace MaskAL.Governance.AI_Governance;
public class AiModelRegistry {
    public string ModelName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public bool IsExplainable { get; set; }
    public bool IsHumanOverrideRequired { get; set; }
}
