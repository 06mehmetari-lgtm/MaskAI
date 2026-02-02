namespace MaskAL.DataPlatform.TimeSeriesDB.RetentionPolicies;
public class DataRetentionPolicy { public int RawDataDays { get; set; } = 30; public int AggregatedDays { get; set; } = 365; }
