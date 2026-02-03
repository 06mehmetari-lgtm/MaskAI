namespace MaskAL.Edge.AuditEdge;

/// <summary>
/// Edge katmanında oluşan her olayın kaydını tutar.
/// 
/// NEDEN: Zero Trust mimarisinde "sonradan kim yaptı?" sorusu cevapsız kalmamalı.
/// SPK, KVKK, GDPR compliance için tüm trafiğin izlenebilir olması gerekir.
/// 
/// ÖNEMLİ: PII (Personally Identifiable Information) içeren alanlar
/// maskeleme kurallarına tabidir. Bu kurallar Governance katmanından gelir.
/// </summary>
public sealed record EdgeAuditRecord
{
    /// <summary>
    /// Benzersiz istek tanımlayıcı - tüm sistemde bu request'i takip eder
    /// Correlation ID olarak da bilinir
    /// </summary>
    public string RequestId { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// İstek yapan client'ın IP adresi
    /// NOT: KVKK kapsamında PII - maskeleme gerekebilir
    /// </summary>
    public string ClientIp { get; init; } = string.Empty;

    /// <summary>
    /// X-Forwarded-For header'dan alınan original IP
    /// Proxy/Load balancer arkasında gerçek IP'yi almak için
    /// </summary>
    public string? OriginalClientIp { get; init; }

    /// <summary>
    /// İstek yapılan route pattern
    /// Örnek: /api/v1/market/prices
    /// </summary>
    public string Route { get; init; } = string.Empty;

    /// <summary>
    /// HTTP method: GET, POST, PUT, DELETE, etc.
    /// </summary>
    public string HttpMethod { get; init; } = string.Empty;

    /// <summary>
    /// Olayın gerçekleştiği zaman (UTC)
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// İstek izin verildi mi?
    /// false = engellendi (WAF, rate limit, auth fail, etc.)
    /// </summary>
    public bool IsAllowed { get; init; }

    /// <summary>
    /// Red sebebi (IsAllowed = false ise)
    /// Örnek: "RateLimitExceeded", "WafRuleTriggered", "InvalidToken"
    /// </summary>
    public string? DenialReason { get; init; }

    /// <summary>
    /// Olayın önem derecesi
    /// </summary>
    public EdgeAuditLevel Level { get; init; } = EdgeAuditLevel.Info;

    /// <summary>
    /// User Agent string - bot detection için önemli
    /// </summary>
    public string? UserAgent { get; init; }

    /// <summary>
    /// Token'dan çözümlenen user ID (varsa)
    /// NOT: PII - maskeleme gerekebilir
    /// </summary>
    public string? UserId { get; init; }

    /// <summary>
    /// Token'dan çözümlenen client ID (API client, mobile app, etc.)
    /// </summary>
    public string? ClientId { get; init; }

    /// <summary>
    /// Request işleme süresi (ms)
    /// Performance monitoring için
    /// </summary>
    public long? ProcessingTimeMs { get; set; }

    /// <summary>
    /// HTTP response status code
    /// </summary>
    public int? ResponseStatusCode { get; set; }

    /// <summary>
    /// Hangi middleware tarafından loglama yapıldı
    /// Örnek: "WafMiddleware", "RateLimitMiddleware"
    /// </summary>
    public string? SourceMiddleware { get; init; }

    /// <summary>
    /// Ek metadata - key/value pairs
    /// Örnek: { "TriggeredRule": "SQL_INJECTION_001", "Pattern": "SELECT * FROM" }
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }

    /// <summary>
    /// PII maskeleme uygulandı mı?
    /// KVKK/GDPR compliance için önemli
    /// </summary>
    public bool IsPiiMasked { get; init; }
}
