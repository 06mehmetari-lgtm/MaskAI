using System.Security.Cryptography;

namespace MaskAL.IdentityAuthority.Authentication.SSO;

public class SsoManager
{
    // Redis simülasyonu (Enterprise ortamda IDistributedCache kullanılır)
    private static readonly Dictionary<string, SsoSession> _sessionStore = new();

    /// <summary>
    /// Yeni bir SSO oturumu başlatır.
    /// </summary>
    public string CreateSession(string userId, string clientId, string ipAddress)
    {
        // Kriptografik olarak güvenli rastgele Session ID
        var sessionIdBytes = RandomNumberGenerator.GetBytes(32);
        var sessionId = Convert.ToBase64String(sessionIdBytes);

        var session = new SsoSession
        {
            SessionId = sessionId,
            UserId = userId,
            ConnectedClientIds = new List<string> { clientId },
            IpAddress = ipAddress,
            ExpiresAt = DateTime.UtcNow.AddHours(8) // 8 Saatlik mesai
        };

        _sessionStore[sessionId] = session;
        return sessionId;
    }

    /// <summary>
    /// Gelen isteğin geçerli bir oturumu var mı kontrol eder.
    /// </summary>
    public bool ValidateSession(string sessionId)
    {
        if (_sessionStore.TryGetValue(sessionId, out var session))
        {
            if (session.IsExpired)
            {
                _sessionStore.Remove(sessionId); // Süresi dolmuşsa sil
                return false;
            }
            return true;
        }
        return false;
    }

    /// <summary>
    /// Single Sign-Out: Kullanıcıyı her yerden çıkarır.
    /// </summary>
    public void EndSession(string sessionId)
    {
        if (_sessionStore.ContainsKey(sessionId))
        {
            // İlerde buraya "Back-Channel Logout" eklenebilir.
            // Yani bağlı olan Client'lara (Web, Mobil) "Çıkış yap" sinyali gönderilir.
            _sessionStore.Remove(sessionId);
        }
    }
}