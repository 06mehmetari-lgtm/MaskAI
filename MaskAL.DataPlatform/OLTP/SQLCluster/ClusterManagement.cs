namespace MaskAL.DataPlatform.OLTP.SQLCluster;

/// <summary>
/// PostgreSQL Cluster bağlantı yönetimi.
/// CQRS deseni için Yazma ve Okuma bağlantılarını ayırır.
/// </summary>
public class ClusterManagement
{
    private readonly string _masterConnectionString;
    private readonly string[] _replicaConnectionStrings;

    public ClusterManagement(string masterConn, string[] replicaConns)
    {
        _masterConnectionString = masterConn;
        _replicaConnectionStrings = replicaConns;
    }

    /// <summary>
    /// Yazma işlemleri için Master sunucuyu verir.
    /// </summary>
    public string GetWriteConnection()
    {
        return _masterConnectionString;
    }

    /// <summary>
    /// Okuma işlemleri için en uygun (Load Balanced) Replica sunucuyu verir.
    /// Round-Robin algoritması kullanır.
    /// </summary>
    public string GetReadConnection()
    {
        // Basit bir Round-Robin simülasyonu
        var index = new System.Random().Next(0, _replicaConnectionStrings.Length);
        return _replicaConnectionStrings[index];
    }
}