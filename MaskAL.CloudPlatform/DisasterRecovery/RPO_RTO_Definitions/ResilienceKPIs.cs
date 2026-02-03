using System;

namespace MaskAL.CloudPlatform.DisasterRecovery.RPO_RTO_Definitions;

/// <summary>
/// İş Sürekliliği ve Felaket Kurtarma Hedefleri (KPIs).
/// </summary>
public static class ResilienceKPIs
{
    // RPO (Recovery Point Objective): En fazla ne kadar veri kaybedebiliriz?
    // Borsa sistemi olduğu için hedef: 0 Saniye (Sync Replication)
    // Ancak Disaster anında kabul edilebilir maksimum: 5 Saniye.
    public static readonly TimeSpan MaxDataLossTolerance = TimeSpan.FromSeconds(5);

    // RTO (Recovery Time Objective): Sistem çökerse kaç dakikada geri gelmeli?
    // Hedef: 15 Dakika içinde başka bölgeden (Region) yayın başlar.
    public static readonly TimeSpan TargetRecoveryTime = TimeSpan.FromMinutes(15);

    // Yedekleme Sıklığı (Veritabanı transaction logları için)
    public static readonly string BackupFrequency = "Realtime-Streaming";

    // Geo-Redundancy: Veriler en az kaç farklı coğrafi bölgede tutulmalı?
    public static readonly int MinimumGeoLocations = 2; // Örn: Istanbul ve Frankfurt
}