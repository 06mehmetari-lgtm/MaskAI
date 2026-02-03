using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using MaskAL.Edge.AuditEdge;

namespace MaskAL.Edge.IdentityProxy.TokenValidation;

/// <summary>
/// Token validation ve claim extraction işlemlerini yürütür.
/// 
/// ZERO TRUST PRENSİBİ:
/// Token var ≠ Güven var
/// 
/// Her token şu açılardan değerlendirilir:
/// 1. Signature geçerli mi?
/// 2. Süresi dolmamış mı?
/// 3. Issuer güvenilir mi?
/// 4. Audience doğru mu?
/// 5. Context şüpheli mi?
/// </summary>
public sealed class TokenValidator
{
    private readonly ILogger<TokenValidator> _logger;
    private readonly TokenValidationParameters _validationParameters;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public TokenValidator(ILogger<TokenValidator> logger, TokenValidationParameters validationParameters)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _validationParameters = validationParameters ?? throw new ArgumentNullException(nameof(validationParameters));
        _tokenHandler = new JwtSecurityTokenHandler();
    }

    /// <summary>
    /// Token'ı validate eder ve claim'leri çıkarır
    /// </summary>
    /// <param name="token">JWT token string</param>
    /// <returns>Validation sonucu ve claim'ler</returns>
    public TokenValidationResult Validate(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogDebug("Token is null or empty");
            return TokenValidationResult.NoToken();
        }

        try
        {
            // Bearer prefix'i varsa kaldır
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = token[7..];
            }

            // Token'ı validate et
            var principal = _tokenHandler.ValidateToken(token, _validationParameters, out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwtToken)
            {
                _logger.LogWarning("Validated token is not a JWT");
                return TokenValidationResult.Invalid("Not a valid JWT token");
            }

            // Claim'leri çıkar
            var claims = ExtractClaims(principal, jwtToken);

            // Trust level'ı belirle
            claims = claims with { TrustLevel = DetermineTrustLevel(claims) };

            _logger.LogDebug("Token validated successfully for user {UserId} with trust level {TrustLevel}",
                claims.UserId, claims.TrustLevel);

            return TokenValidationResult.Valid(claims);
        }
        catch (SecurityTokenExpiredException ex)
        {
            _logger.LogDebug(ex, "Token has expired");
            return TokenValidationResult.Expired(ex.Expires);
        }
        catch (SecurityTokenInvalidSignatureException ex)
        {
            _logger.LogWarning(ex, "Token has invalid signature - possible tampering");
            return TokenValidationResult.Invalid("Invalid signature");
        }
        catch (SecurityTokenInvalidIssuerException ex)
        {
            _logger.LogWarning(ex, "Token has untrusted issuer: {Issuer}", ex.InvalidIssuer);
            return TokenValidationResult.Invalid($"Untrusted issuer: {ex.InvalidIssuer}");
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning(ex, "Token validation failed: {Message}", ex.Message);
            return TokenValidationResult.Invalid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during token validation");
            return TokenValidationResult.Invalid("Validation error");
        }
    }

    /// <summary>
    /// Principal'dan TokenClaims oluşturur
    /// </summary>
    private TokenClaims ExtractClaims(ClaimsPrincipal principal, JwtSecurityToken jwtToken)
    {
        return new TokenClaims
        {
            UserId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? principal.FindFirstValue("sub")
                    ?? string.Empty,
            ClientId = principal.FindFirstValue("client_id")
                      ?? principal.FindFirstValue("azp")
                      ?? string.Empty,
            Scopes = principal.FindAll("scope")
                            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                            .Distinct()
                            .ToList(),
            Roles = principal.FindAll(ClaimTypes.Role)
                           .Concat(principal.FindAll("roles"))
                           .Select(c => c.Value)
                           .Distinct()
                           .ToList(),
            IssuedAt = jwtToken.IssuedAt,
            ExpiresAt = jwtToken.ValidTo,
            Issuer = jwtToken.Issuer,
            Audience = jwtToken.Audiences.FirstOrDefault() ?? string.Empty,
            TokenId = jwtToken.Id,
            SessionId = principal.FindFirstValue("sid"),
            IsMfaVerified = principal.FindFirstValue("amr")?.Contains("mfa") ?? false,
            CustomClaims = ExtractCustomClaims(principal)
        };
    }

    /// <summary>
    /// Standart olmayan custom claim'leri çıkarır
    /// </summary>
    private static Dictionary<string, string>? ExtractCustomClaims(ClaimsPrincipal principal)
    {
        var standardClaims = new HashSet<string>
        {
            ClaimTypes.NameIdentifier, "sub", "client_id", "azp", "scope",
            ClaimTypes.Role, "roles", "iat", "exp", "iss", "aud", "jti", "sid", "amr"
        };

        var customClaims = principal.Claims
            .Where(c => !standardClaims.Contains(c.Type))
            .GroupBy(c => c.Type)
            .ToDictionary(g => g.Key, g => g.First().Value);

        return customClaims.Count > 0 ? customClaims : null;
    }

    /// <summary>
    /// Context bazlı trust level belirleme
    /// </summary>
    private TokenTrustLevel DetermineTrustLevel(TokenClaims claims)
    {
        // Token invalid veya expired ise
        if (string.IsNullOrEmpty(claims.UserId))
        {
            return TokenTrustLevel.None;
        }

        // System client ise (internal service-to-service)
        if (claims.ClientId.StartsWith("system-", StringComparison.OrdinalIgnoreCase))
        {
            return TokenTrustLevel.System;
        }

        // MFA verified ise
        if (claims.IsMfaVerified)
        {
            return TokenTrustLevel.High;
        }

        // Fresh token ise (son 5 dakika içinde alınmış)
        var tokenAge = DateTime.UtcNow - claims.IssuedAt;
        if (tokenAge.TotalMinutes < 5)
        {
            return TokenTrustLevel.High;
        }

        // Normal token
        if (tokenAge.TotalHours < 1)
        {
            return TokenTrustLevel.Medium;
        }

        // Eski token
        return TokenTrustLevel.Low;
    }
}

/// <summary>
/// Token validation sonucu
/// </summary>
public sealed class TokenValidationResult
{
    public bool IsValid { get; init; }
    public TokenClaims? Claims { get; init; }
    public string? Error { get; init; }
    public TokenValidationFailureReason FailureReason { get; init; }
    public DateTime? ExpiredAt { get; init; }

    public static TokenValidationResult Valid(TokenClaims claims) => new()
    {
        IsValid = true,
        Claims = claims,
        FailureReason = TokenValidationFailureReason.None
    };

    public static TokenValidationResult NoToken() => new()
    {
        IsValid = false,
        Error = "No token provided",
        FailureReason = TokenValidationFailureReason.NoToken
    };

    public static TokenValidationResult Invalid(string error) => new()
    {
        IsValid = false,
        Error = error,
        FailureReason = TokenValidationFailureReason.Invalid
    };

    public static TokenValidationResult Expired(DateTime expiredAt) => new()
    {
        IsValid = false,
        Error = "Token expired",
        FailureReason = TokenValidationFailureReason.Expired,
        ExpiredAt = expiredAt
    };
}

/// <summary>
/// Token validation başarısızlık sebepleri
/// </summary>
public enum TokenValidationFailureReason
{
    None = 0,
    NoToken = 1,
    Invalid = 2,
    Expired = 3,
    Revoked = 4,
    InsufficientTrust = 5
}

/// <summary>
/// Token validation middleware
/// </summary>
public sealed class TokenValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly TokenValidator _tokenValidator;
    private readonly IEnumerable<IIdentityPolicy> _policies;
    private readonly ILogger<TokenValidationMiddleware> _logger;

    public TokenValidationMiddleware(
        RequestDelegate next,
        TokenValidator tokenValidator,
        IEnumerable<IIdentityPolicy> policies,
        ILogger<TokenValidationMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _tokenValidator = tokenValidator ?? throw new ArgumentNullException(nameof(tokenValidator));
        _policies = policies ?? throw new ArgumentNullException(nameof(policies));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        var method = context.Request.Method;

        // İlgili policy'yi bul
        var policy = _policies.FirstOrDefault(p => p.AppliesTo(path, method))
                    ?? new DefaultIdentityPolicy();

        // Public endpoint ise token kontrolü yapma
        if (policy.RequiredTrustLevel == TokenTrustLevel.None)
        {
            await _next(context);
            return;
        }

        // Token'ı al ve validate et
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        var validationResult = _tokenValidator.Validate(authHeader);

        if (!validationResult.IsValid)
        {
            await HandleUnauthorized(context, validationResult);
            return;
        }

        // Policy değerlendirmesi
        var policyResult = policy.Evaluate(validationResult.Claims!);
        if (!policyResult.IsSuccess)
        {
            await HandleForbidden(context, policyResult);
            return;
        }

        // Context'e claim'leri ekle
        context.Items["EdgeUserId"] = validationResult.Claims!.UserId;
        context.Items["EdgeClientId"] = validationResult.Claims!.ClientId;
        context.Items["EdgeClaims"] = validationResult.Claims;

        await _next(context);
    }

    private async Task HandleUnauthorized(HttpContext context, TokenValidationResult result)
    {
        _logger.LogDebug("Unauthorized request: {Error}", result.Error);

        // Audit kaydını güncelle
        if (context.Items["EdgeAuditRecord"] is EdgeAuditRecord auditRecord)
        {
            context.Items["EdgeAuditRecord"] = auditRecord with
            {
                IsAllowed = false,
                DenialReason = $"TokenValidation: {result.Error}",
                Level = EdgeAuditLevel.Security
            };
        }

        context.Response.StatusCode = 401;
        context.Response.Headers.WWWAuthenticate = "Bearer";
        await context.Response.WriteAsJsonAsync(new
        {
            error = "unauthorized",
            message = result.Error
        });
    }

    private async Task HandleForbidden(HttpContext context, PolicyEvaluationResult result)
    {
        _logger.LogDebug("Forbidden request: {Reason}", result.FailureReason);

        // Audit kaydını güncelle
        if (context.Items["EdgeAuditRecord"] is EdgeAuditRecord auditRecord)
        {
            context.Items["EdgeAuditRecord"] = auditRecord with
            {
                IsAllowed = false,
                DenialReason = $"PolicyViolation: {result.FailureReason}",
                Level = EdgeAuditLevel.Security
            };
        }

        context.Response.StatusCode = 403;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "forbidden",
            message = result.FailureReason
        });
    }
}

/// <summary>
/// Token validation middleware extension
/// </summary>
public static class TokenValidationMiddlewareExtensions
{
    public static IApplicationBuilder UseTokenValidation(this IApplicationBuilder app)
    {
        return app.UseMiddleware<TokenValidationMiddleware>();
    }
}
