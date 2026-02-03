namespace MaskAL.DataPlatform.TimeSeriesDB.RetentionPolicies;

/// <summary>
/// Veri saklama politikaları.
/// Veri eskidikçe detay seviyesi azaltılır (Downsampling) diskten tasarruf edilir.
/// </summary>
public static class RetentionPolicy
{
    // Ham veriler (Her saniye): 7 gün sakla
    public const string RawData = "7d";

    // 1 Dakikalık mumlar: 30 gün sakla
    public const string OneMinuteResolution = "30d";

    // 1 Saatlik mumlar: 1 yıl sakla
    public const string OneHourResolution = "365d";

    // 1 Günlük mumlar: Sonsuza kadar sakla (Archive)
    public const string OneDayResolution = "INF";
}