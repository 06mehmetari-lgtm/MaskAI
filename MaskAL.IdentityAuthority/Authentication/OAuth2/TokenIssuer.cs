using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace MaskAL.IdentityAuthority.Authentication.OAuth2;

/// <summary>
/// JWT (JSON Web Token) üretiminden sorumlu servis.
/// HS256 veya RS256 algoritmalarıyla token imzalar.
/// </summary>
public class TokenIssuer
{
    private readonly IConfiguration _configuration;

    public TokenIssuer(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>
    /// Kullanıcı bilgileri ve yetkileriyle güvenli bir Access Token üretir.
    /// </summary>
    public string GenerateAccessToken(string userId, string email, IEnumerable<string> roles, IEnumerable<string> scopes)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), // Token ID (Replay attack önlemek için)
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        // Rolleri ekle
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        // Scope (Yetki Alanı) ekle (Örn: "market.read", "trade.write")
        if (scopes.Any())
        {
            claims.Add(new Claim("scope", string.Join(" ", scopes)));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(15), // Access Token kısa ömürlü olmalı (15 dk)
            Issuer = jwtSettings["Issuer"],
            Audience = jwtSettings["Audience"],
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(secretKey), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}