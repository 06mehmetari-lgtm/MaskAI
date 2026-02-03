namespace MaskAL.Edge.IdentityProxy.TokenValidation;

/// <summary>
/// Token'ın güvenilirlik seviyesini tanımlar.
/// 
/// NEDEN Zero Trust?: "Token var" = "Güven var" DEĞİLDİR!
/// Token'ın nereden geldiği, ne zaman oluşturulduğu, hangi context'te
/// kullanıldığı gibi faktörler güven seviyesini belirler.
/// 
/// KULLANIM: Yüksek riskli işlemler (örn: kripto transfer) için
/// High veya System trust level gerekebilir.
/// </summary>
public enum TokenTrustLevel
{
    /// <summary>
    /// Güven yok - Anonim veya geçersiz token
    /// Sadece public endpoint'lere erişebilir
    /// </summary>
    None = 0,

    /// <summary>
    /// Düşük güven - Token valid ama context şüpheli
    /// Örnek: Yeni IP'den login, unusual time
    /// </summary>
    Low = 1,

    /// <summary>
    /// Orta güven - Normal operasyon
    /// Standart API erişimi için yeterli
    /// </summary>
    Medium = 2,

    /// <summary>
    /// Yüksek güven - Doğrulanmış token ve context
    /// Örnek: 2FA tamamlanmış, bilinen IP
    /// Finansal işlemler için gerekli
    /// </summary>
    High = 3,

    /// <summary>
    /// Sistem güveni - Internal service-to-service
    /// Sadece internal servisler için
    /// </summary>
    System = 4
}
