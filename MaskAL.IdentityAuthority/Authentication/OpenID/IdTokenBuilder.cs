using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace MaskAL.IdentityAuthority.Authentication.OpenID;

/// <summary>
/// OIDC (OpenID Connect) için ID Token üreten servis.
/// Bu token, kullanıcının kimliğini istemci uygulamaya (Frontend) kanıtlar.
/// </summary>
public class IdTokenBuilder
{
    private readonly IConfiguration _configuration;

    public IdTokenBuilder(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>
    /// Kullanıcı profiline göre ID Token oluşturur.
    /// </summary>
    /// <param name="profile">Kullanıcı bilgileri</param>
    /// <param name="nonce">Replay saldırılarını önlemek için rastgele string (Frontend gönderir)</param>
    /// <param name="clientId">Token'ı isteyen uygulamanın ID'si</param>
    public string BuildIdToken(OpenIdProfile profile, string nonce, string clientId)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, profile.Subject),
            new(JwtRegisteredClaimNames.Iss, jwtSettings["Issuer"]!),
            new(JwtRegisteredClaimNames.Aud, clientId), // ID Token sadece Client içindir
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Exp, DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64), // ID Token çok kısa ömürlüdür
            new("nonce", nonce) // Güvenlik için şart
        };

        // Opsiyonel alanlar
        if (!string.IsNullOrEmpty(profile.Name)) claims.Add(new Claim("name", profile.Name));
        if (!string.IsNullOrEmpty(profile.Email)) claims.Add(new Claim("email", profile.Email));
        if (profile.EmailVerified) claims.Add(new Claim("email_verified", "true"));
        if (!string.IsNullOrEmpty(profile.Picture)) claims.Add(new Claim("picture", profile.Picture));

        claims.Add(new Claim("auth_time", profile.AuthTime.ToString()));

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(secretKey), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}