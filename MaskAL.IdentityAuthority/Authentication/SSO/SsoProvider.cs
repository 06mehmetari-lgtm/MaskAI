namespace MaskAL.IdentityAuthority.Authentication.SSO;

/// <summary>
/// Merkezi Tekil Oturum (SSO) kaydı.
/// Genellikle Redis gibi dağıtık bir önbellekte tutulur.
/// </summary>
public record SsoSession
{
    /// <summary>
    /// Oturumun benzersiz ID'si (Cookie'de saklanan değer).
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// Oturumu açan kullanıcı.
    /// </summary>
    public required string UserId { get; init; }

    /// <summary>
    /// Bu oturum üzerinden hangi uygulamalara giriş yapıldı?
    /// (Single Sign-Out için gereklidir. Çıkış yapınca hepsinden düşer.)
    /// </summary>
    public List<string> ConnectedClientIds { get; init; } = new();

    /// <summary>
    /// Kullanıcının IP adresi (Güvenlik kontrolü için).
    /// </summary>
    public required string IpAddress { get; init; }

    /// <summary>
    /// Oturumun son kullanma tarihi.
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;
}