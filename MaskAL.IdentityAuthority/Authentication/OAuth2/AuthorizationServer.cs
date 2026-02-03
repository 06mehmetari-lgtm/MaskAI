namespace MaskAL.IdentityAuthority.Authentication.OAuth2;

/// <summary>
/// OAuth2 protokolünün ana sunucu mantığı.
/// Client Credentials ve Authorization Code akışlarını yönetir.
/// </summary>
public class AuthorizationServer
{
    // İzin verilen Client'lar (Normalde veritabanından gelir)
    private readonly Dictionary<string, string> _validClients = new()
    {
        { "MaskAL_Web_App", "client_secret_web_123" },
        { "MaskAL_Mobile_App", "client_secret_mobile_456" },
        { "Algo_Trading_Bot", "client_secret_bot_789" }
    };

    public bool ValidateClient(string clientId, string clientSecret)
    {
        if (_validClients.TryGetValue(clientId, out var storedSecret))
        {
            return storedSecret == clientSecret;
        }
        return false;
    }

    /// <summary>
    /// İstenen yetkilerin (Scopes) geçerli olup olmadığını kontrol eder.
    /// </summary>
    public bool ValidateScopes(string requestedScopes)
    {
        var validScopes = new[] { "market.read", "trade.execute", "portfolio.view" };
        var scopes = requestedScopes.Split(' ');

        return scopes.All(s => validScopes.Contains(s));
    }
}