
namespace MaskAL.AI.Platform.FeatureStore.Entities;
public class Feature { public string Name { get; set; } = string.Empty; public string DataType { get; set; } = "decimal"; }
public class FeatureValue { public string FeatureName { get; set; } = string.Empty; public object Value { get; set; } = 0; public DateTime Timestamp { get; set; } }
public class FeatureSet { public string Id { get; set; } = string.Empty; public List<Feature> Features { get; set; } = new(); }
