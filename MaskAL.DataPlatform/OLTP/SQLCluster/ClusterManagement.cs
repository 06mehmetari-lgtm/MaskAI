namespace MaskAL.DataPlatform.OLTP.SQLCluster;
public class FailoverManager { public string PrimaryNode { get; set; } = "Postgre-Primary"; public bool IsHealthy { get; set; } = true; }
public class SchemaMigrations { public int CurrentVersion { get; set; } }
