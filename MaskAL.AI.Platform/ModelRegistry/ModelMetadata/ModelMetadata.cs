namespace MaskAL.AI.Platform.ModelRegistry.ModelMetadata;
public class ModelMetadata { 
    public string ModelId { get; set; } = string.Empty; 
    public string Version { get; set; } = "1.0.0"; 
    public DateTime TrainedAt { get; set; } = DateTime.UtcNow; 
    public bool IsProduction { get; set; } 
}
