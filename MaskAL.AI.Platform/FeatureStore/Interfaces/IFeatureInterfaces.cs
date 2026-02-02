namespace MaskAL.AI.Platform.FeatureStore.Interfaces;
public interface IFeatureStore { void SaveFeature(string name, object value); object GetFeature(string name); }
public interface IFeaturePipeline { void Execute(); }
