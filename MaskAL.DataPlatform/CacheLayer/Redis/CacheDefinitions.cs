using System;

namespace MaskAL.DataPlatform.CacheLayer.Redis;

/// <summary>
/// Redis önbellek tanımları.
/// </summary>
public static class CacheDefinitions
{
    // --- Key Patterns (Anahtar Şablonları) ---

    // Örn: "market:ticker:BTCUSDT"
    public const string TickerKeyFormat = "market:ticker:{0}";

    // Örn: "user:session:GUID"
    public const string UserSessionKeyFormat = "user:session:{0}";

    // Örn: "system:config:global"
    public const string SystemConfigKey = "system:config:global";

    // Örn: "security:blacklist:ip:192.168.1.1"
    public const string BlacklistedIpKeyFormat = "security:blacklist:ip:{0}";

    // --- Expiration Policies (Süreler) ---

    // Fiyatlar çok hızlı değişir, cache'de sadece 1 saniye kalsın.
    public static readonly TimeSpan TickerExpiration = TimeSpan.FromSeconds(1);

    // Kullanıcı oturumu 30 dakika pasif kalırsa düşsün.
    public static readonly TimeSpan SessionExpiration = TimeSpan.FromMinutes(30);

    // Kara liste IP'leri 24 saat engelli kalsın.
    public static readonly TimeSpan BlacklistExpiration = TimeSpan.FromHours(24);
}