namespace MaskAL.DataPlatform.OLAP.DataWarehouse;
public class FactTable { public string TableName { get; set; } = string.Empty; public long RowCount { get; set; } }
public class ETLPipeline { public string Source { get; set; } = "OLTP"; public string Destination { get; set; } = "BigQuery"; }
