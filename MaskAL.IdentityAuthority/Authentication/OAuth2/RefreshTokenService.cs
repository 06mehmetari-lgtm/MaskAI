using System.Security.Cryptography;

namespace MaskAL.IdentityAuthority.Authentication.OAuth2;

public record RefreshToken
{
    public string Token { get; init; }
    public string UserId { get; init; }
    public DateTime ExpiryDate { get; init; }
    public bool IsRevoked { get; set; } // Token iptal edildi mi?
    public string CreatedByIp { get; init; }
}

/// <summary>
/// Uzun ömürlü oturum anahtarlarını (Refresh Token) yönetir.
/// Kriptografik olarak güvenli rastgele sayılar kullanır.
/// </summary>
public class RefreshTokenService
{
    // Gerçek hayatta burası Redis veya Veritabanı olmalı.
    private static readonly List<RefreshToken> _tokenStore = new();

    public RefreshToken GenerateRefreshToken(string userId, string ipAddress)
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);

        var token = new RefreshToken
        {
            Token = Convert.ToBase64String(randomNumber),
            UserId = userId,
            ExpiryDate = DateTime.UtcNow.AddDays(7), // 7 Gün geçerli
            CreatedByIp = ipAddress,
            IsRevoked = false
        };

        _tokenStore.Add(token);
        return token;
    }

    public bool ValidateRefreshToken(string token, string userId)
    {
        var storedToken = _tokenStore.FirstOrDefault(x => x.Token == token && x.UserId == userId);

        if (storedToken == null) return false;
        if (storedToken.IsRevoked) return false; // İptal edilmişse geçersiz
        if (storedToken.ExpiryDate < DateTime.UtcNow) return false; // Süresi dolmuşsa geçersiz

        return true;
    }

    /// <summary>
    /// Güvenlik ihlali durumunda token'ı iptal eder (Revoke).
    /// </summary>
    public void RevokeToken(string token)
    {
        var storedToken = _tokenStore.FirstOrDefault(x => x.Token == token);
        if (storedToken != null)
        {
            storedToken.IsRevoked = true;
        }
    }
}