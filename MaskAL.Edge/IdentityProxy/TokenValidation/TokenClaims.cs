namespace MaskAL.Edge.IdentityProxy.TokenValidation;

/// <summary>
/// Token'dan çözümlenen claim'leri içerir.
/// 
/// NEDEN: JWT token içindeki claim'leri tip-güvenli bir şekilde
/// Edge katmanında diğer middleware'lere iletmek için kullanılır.
/// 
/// ZERO TRUST: Sadece claim'lerin varlığı yetmez!
/// Her claim bir context içinde değerlendirilmeli.
/// </summary>
public sealed record TokenClaims
{
    /// <summary>
    /// Benzersiz kullanıcı tanımlayıcı (subject claim)
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// Client application ID - hangi uygulama token'ı aldı
    /// Örnek: "mobile-app", "web-frontend", "trading-bot"
    /// </summary>
    public string ClientId { get; init; } = string.Empty;

    /// <summary>
    /// Token'ın izin verdiği scope'lar
    /// Örnek: ["market:read", "portfolio:write", "trade:execute"]
    /// </summary>
    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Kullanıcının rolleri
    /// Örnek: ["user", "premium", "analyst"]
    /// </summary>
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Token'ın güvenilirlik seviyesi
    /// Context ve token validation sonuçlarına göre belirlenir
    /// </summary>
    public TokenTrustLevel TrustLevel { get; init; } = TokenTrustLevel.None;

    /// <summary>
    /// Token'ın oluşturulma zamanı (iat claim)
    /// </summary>
    public DateTime IssuedAt { get; init; }

    /// <summary>
    /// Token'ın geçerlilik bitiş zamanı (exp claim)
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    /// Token'ı veren authority (iss claim)
    /// </summary>
    public string Issuer { get; init; } = string.Empty;

    /// <summary>
    /// Hedef audience (aud claim)
    /// </summary>
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// JWT ID - token'ın benzersiz tanımlayıcısı (jti claim)
    /// Token revocation kontrolü için kullanılır
    /// </summary>
    public string? TokenId { get; init; }

    /// <summary>
    /// Session ID - aynı session'daki token'ları gruplar
    /// </summary>
    public string? SessionId { get; init; }

    /// <summary>
    /// Token tipi
    /// </summary>
    public string TokenType { get; init; } = "access_token";

    /// <summary>
    /// Multi-Factor Authentication tamamlandı mı?
    /// Yüksek güvenlik gerektiren işlemler için kontrol edilir
    /// </summary>
    public bool IsMfaVerified { get; init; }

    /// <summary>
    /// Ek özel claim'ler
    /// </summary>
    public IReadOnlyDictionary<string, string>? CustomClaims { get; init; }

    /// <summary>
    /// Belirli bir scope'un var olup olmadığını kontrol eder
    /// </summary>
    public bool HasScope(string scope) => Scopes.Contains(scope, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Belirli bir rolün var olup olmadığını kontrol eder
    /// </summary>
    public bool HasRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Token'ın süresinin dolup dolmadığını kontrol eder
    /// </summary>
    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    /// <summary>
    /// Token'ın geçerli olup olmadığını kontrol eder
    /// (süresi dolmamış ve trust level None değil)
    /// </summary>
    public bool IsValid => !IsExpired && TrustLevel != TokenTrustLevel.None;
}
