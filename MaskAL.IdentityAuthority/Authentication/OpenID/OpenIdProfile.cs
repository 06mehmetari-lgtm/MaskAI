namespace MaskAL.IdentityAuthority.Authentication.OpenID;

/// <summary>
/// OpenID Connect protokolüne uygun kullanıcı profili.
/// "id_token" içerisine gömülecek verilerdir.
/// </summary>
public record OpenIdProfile
{
    /// <summary>
    /// Kullanıcının sistemdeki benzersiz ID'si (Subject).
    /// </summary>
    public required string Subject { get; init; }

    /// <summary>
    /// Görünen İsim (Display Name).
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Takma ad veya kullanıcı adı.
    /// </summary>
    public string? PreferredUsername { get; init; }

    /// <summary>
    /// Doğrulanmış e-posta adresi.
    /// </summary>
    public string? Email { get; init; }
    public bool EmailVerified { get; init; }

    /// <summary>
    /// Profil fotoğrafı URL'i.
    /// </summary>
    public string? Picture { get; init; }

    /// <summary>
    /// Kullanıcının yerel ayarı (Örn: "tr-TR").
    /// </summary>
    public string Locale { get; init; } = "tr-TR";

    /// <summary>
    /// Son giriş zamanı (Unix Time).
    /// </summary>
    public long AuthTime { get; init; }
}