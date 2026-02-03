using System.Net;

namespace MaskAL.Edge.EdgeSecurity.DDoSProtection;

/// <summary>
/// DDoS koruma politikalarını tanımlar.
/// 
/// NEDEN: Distributed Denial of Service saldırıları sistemi
/// çökertebilir. Bu politikalar Edge seviyesinde aşırı trafiği
/// tespit edip engelleyerek Application'ı korur.
/// 
/// DİKKAT: Yanlış eşik değerleri gerçek kullanıcıları engelleyebilir.
/// Production'da dikkatli kalibrasyon gerekir.
/// </summary>
public sealed class DdosPolicy
{
    /// <summary>
    /// Politika adı
    /// </summary>
    public string PolicyName { get; init; } = "Default";

    /// <summary>
    /// Tek IP'den saniyede maksimum istek sayısı
    /// Bu değer aşılırsa IP geçici olarak engellenir
    /// </summary>
    public int MaxRequestsPerSecondPerIp { get; init; } = 100;

    /// <summary>
    /// Tek IP'den dakikada maksimum istek sayısı
    /// Daha uzun vadeli spam kontrolü için
    /// </summary>
    public int MaxRequestsPerMinutePerIp { get; init; } = 1000;

    /// <summary>
    /// Toplam sistemde saniyede maksimum istek sayısı
    /// Sistem geneli koruma
    /// </summary>
    public int MaxRequestsPerSecondTotal { get; init; } = 10000;

    /// <summary>
    /// IP engellendiğinde ban süresi
    /// </summary>
    public TimeSpan BanDuration { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Soft ban süresi (ilk ihlaller için)
    /// Soft ban sırasında captcha gösterilebilir
    /// </summary>
    public TimeSpan SoftBanDuration { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Kalıcı ban öncesi soft ban sayısı
    /// </summary>
    public int SoftBanCountBeforeHardBan { get; init; } = 3;

    /// <summary>
    /// Whitelist'teki IP'ler (CIDR notation destekler)
    /// Örnek: "10.0.0.0/8" internal ağ
    /// </summary>
    public IReadOnlyList<string> WhitelistedIpRanges { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Blacklist'teki IP'ler (bilinen kötü IP'ler)
    /// </summary>
    public IReadOnlyList<string> BlacklistedIpRanges { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Aktif mi?
    /// Emergency durumunda kapatılabilir
    /// </summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    /// Connection burst limiti
    /// Aynı IP'den çok hızlı ardışık bağlantı tespiti
    /// </summary>
    public int ConnectionBurstLimit { get; init; } = 20;

    /// <summary>
    /// Burst kontrol penceresi
    /// </summary>
    public TimeSpan BurstWindow { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Slowloris saldırı koruması - request timeout
    /// </summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Maksimum request body boyutu (bytes)
    /// Large payload saldırılarına karşı
    /// </summary>
    public long MaxRequestBodySize { get; init; } = 10 * 1024 * 1024; // 10MB
}

/// <summary>
/// IP'nin DDoS durumu
/// </summary>
public sealed class IpDdosStatus
{
    public string IpAddress { get; init; } = string.Empty;
    public int RequestCountLastSecond { get; set; }
    public int RequestCountLastMinute { get; set; }
    public DateTime LastRequestTime { get; set; }
    public int SoftBanCount { get; set; }
    public DateTime? BannedUntil { get; set; }
    public bool IsHardBanned { get; set; }
    public List<DateTime> RecentConnections { get; init; } = new();

    public bool IsBanned => BannedUntil.HasValue && DateTime.UtcNow < BannedUntil.Value;
}

/// <summary>
/// DDoS tespit sonucu
/// </summary>
public enum DdosDetectionResult
{
    /// <summary>
    /// Normal trafik
    /// </summary>
    Clean = 0,

    /// <summary>
    /// Şüpheli trafik - rate limit'e yaklaşıyor
    /// </summary>
    Suspicious = 1,

    /// <summary>
    /// Rate limit aşıldı - soft ban
    /// </summary>
    RateLimitExceeded = 2,

    /// <summary>
    /// Burst tespit edildi
    /// </summary>
    BurstDetected = 3,

    /// <summary>
    /// Hard ban - IP blacklist'te veya çok fazla ihlal
    /// </summary>
    Banned = 4,

    /// <summary>
    /// Whitelist'te - kontrol yok
    /// </summary>
    Whitelisted = 5
}

/// <summary>
/// CIDR IP range kontrolü için helper
/// </summary>
public static class IpRangeHelper
{
    public static bool IsInRange(string ipAddress, string cidrRange)
    {
        try
        {
            if (!cidrRange.Contains('/'))
            {
                // Tek IP
                return ipAddress == cidrRange;
            }

            var parts = cidrRange.Split('/');
            var networkAddress = IPAddress.Parse(parts[0]);
            var maskBits = int.Parse(parts[1]);

            var ipBytes = IPAddress.Parse(ipAddress).GetAddressBytes();
            var networkBytes = networkAddress.GetAddressBytes();

            if (ipBytes.Length != networkBytes.Length)
            {
                return false;
            }

            var wholeBytes = maskBits / 8;
            var remainingBits = maskBits % 8;

            for (var i = 0; i < wholeBytes; i++)
            {
                if (ipBytes[i] != networkBytes[i])
                {
                    return false;
                }
            }

            if (remainingBits > 0)
            {
                var mask = (byte)(0xFF << (8 - remainingBits));
                if ((ipBytes[wholeBytes] & mask) != (networkBytes[wholeBytes] & mask))
                {
                    return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
