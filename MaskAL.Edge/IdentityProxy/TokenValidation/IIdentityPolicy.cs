namespace MaskAL.Edge.IdentityProxy.TokenValidation;

/// <summary>
/// Token validation policy interface.
/// 
/// NEDEN: Farklı endpoint'ler veya client'lar için farklı
/// validation kuralları uygulanabilir.
/// 
/// ÖRNEK:
/// - Public API: Sadece signature kontrolü
/// - Trading API: High trust level + MFA gerekli
/// - Admin API: System trust level gerekli
/// </summary>
public interface IIdentityPolicy
{
    /// <summary>
    /// Policy'nin benzersiz adı
    /// </summary>
    string PolicyName { get; }

    /// <summary>
    /// Bu request için policy uygulanabilir mi?
    /// </summary>
    /// <param name="path">Request path</param>
    /// <param name="method">HTTP method</param>
    bool AppliesTo(string path, string method);

    /// <summary>
    /// Minimum gerekli trust level
    /// </summary>
    TokenTrustLevel RequiredTrustLevel { get; }

    /// <summary>
    /// Gerekli scope'lar (herhangi biri yeterli)
    /// </summary>
    IReadOnlyList<string> RequiredScopes { get; }

    /// <summary>
    /// Gerekli roller (herhangi biri yeterli)
    /// </summary>
    IReadOnlyList<string> RequiredRoles { get; }

    /// <summary>
    /// MFA zorunlu mu?
    /// </summary>
    bool RequiresMfa { get; }

    /// <summary>
    /// Token revocation kontrolü yapılacak mı?
    /// Performance vs Security trade-off
    /// </summary>
    bool CheckRevocation { get; }

    /// <summary>
    /// Token claim'lerini policy'ye göre değerlendirir
    /// </summary>
    /// <param name="claims">Çözümlenmiş token claim'leri</param>
    /// <returns>Validation sonucu</returns>
    PolicyEvaluationResult Evaluate(TokenClaims claims);
}

/// <summary>
/// Policy değerlendirme sonucu
/// </summary>
public sealed class PolicyEvaluationResult
{
    /// <summary>
    /// Başarılı mı?
    /// </summary>
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Başarısızlık sebebi
    /// </summary>
    public string? FailureReason { get; init; }

    /// <summary>
    /// Eksik scope'lar
    /// </summary>
    public IReadOnlyList<string>? MissingScopes { get; init; }

    /// <summary>
    /// Eksik roller
    /// </summary>
    public IReadOnlyList<string>? MissingRoles { get; init; }

    /// <summary>
    /// Mevcut trust level
    /// </summary>
    public TokenTrustLevel ActualTrustLevel { get; init; }

    /// <summary>
    /// Gerekli trust level
    /// </summary>
    public TokenTrustLevel RequiredTrustLevel { get; init; }

    public static PolicyEvaluationResult Success() => new() { IsSuccess = true };

    public static PolicyEvaluationResult Failure(string reason) => new()
    {
        IsSuccess = false,
        FailureReason = reason
    };

    public static PolicyEvaluationResult InsufficientTrustLevel(TokenTrustLevel actual, TokenTrustLevel required) => new()
    {
        IsSuccess = false,
        FailureReason = $"Insufficient trust level. Required: {required}, Actual: {actual}",
        ActualTrustLevel = actual,
        RequiredTrustLevel = required
    };
}

/// <summary>
/// Varsayılan identity policy - tüm endpoint'ler için
/// </summary>
public sealed class DefaultIdentityPolicy : IIdentityPolicy
{
    public string PolicyName => "Default";

    public bool AppliesTo(string path, string method) => true;

    public TokenTrustLevel RequiredTrustLevel => TokenTrustLevel.Medium;

    public IReadOnlyList<string> RequiredScopes => Array.Empty<string>();

    public IReadOnlyList<string> RequiredRoles => Array.Empty<string>();

    public bool RequiresMfa => false;

    public bool CheckRevocation => false;

    public PolicyEvaluationResult Evaluate(TokenClaims claims)
    {
        if (claims.TrustLevel < RequiredTrustLevel)
        {
            return PolicyEvaluationResult.InsufficientTrustLevel(claims.TrustLevel, RequiredTrustLevel);
        }

        if (claims.IsExpired)
        {
            return PolicyEvaluationResult.Failure("Token expired");
        }

        return PolicyEvaluationResult.Success();
    }
}

/// <summary>
/// Public endpoint'ler için policy - authentication gerekmez
/// </summary>
public sealed class PublicEndpointPolicy : IIdentityPolicy
{
    public string PolicyName => "Public";

    public bool AppliesTo(string path, string method)
    {
        // Public endpoint pattern'leri
        return path.StartsWith("/api/public/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/", StringComparison.OrdinalIgnoreCase);
    }

    public TokenTrustLevel RequiredTrustLevel => TokenTrustLevel.None;

    public IReadOnlyList<string> RequiredScopes => Array.Empty<string>();

    public IReadOnlyList<string> RequiredRoles => Array.Empty<string>();

    public bool RequiresMfa => false;

    public bool CheckRevocation => false;

    public PolicyEvaluationResult Evaluate(TokenClaims claims)
    {
        // Public endpoint'ler için her zaman başarılı
        return PolicyEvaluationResult.Success();
    }
}
