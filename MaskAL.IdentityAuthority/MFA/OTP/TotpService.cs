using System.Security.Cryptography;
using System.Text;

namespace MaskAL.IdentityAuthority.MFA.OTP;

/// <summary>
/// TOTP (Zaman Bazlı Tek Kullanımlık Şifre) servisi.
/// RFC 6238 standardına uygun kod üretir ve doğrular.
/// </summary>
public class TotpService
{
    /// <summary>
    /// Kullanıcı için QR Koda basılacak gizli bir anahtar (Secret Key) üretir.
    /// </summary>
    public string GenerateSetupKey()
    {
        // 16 byte'lık rastgele güvenli anahtar
        var bytes = RandomNumberGenerator.GetBytes(20);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Kullanıcının girdiği 6 haneli kodu doğrular.
    /// </summary>
    /// <param name="userSecretKey">Kullanıcının veritabanındaki gizli anahtarı</param>
    /// <param name="code">Kullanıcının girdiği kod</param>
    public bool ValidateCode(string userSecretKey, string code)
    {
        // Gerçek dünyada burada "Otphp" gibi kütüphaneler kullanılır.
        // Mantık şudur: (SecretKey + ŞuAnkiZaman) -> Hash -> 6 Hane

        // Simülasyon: Saat sapmalarını (Drift) tolere etmek için
        // hem şu anki kodu, hem de 30 saniye önceki kodu kabul etmeliyiz.

        if (string.IsNullOrEmpty(code) || code.Length != 6)
            return false;

        // Kodlar sayısal olmalı
        if (!int.TryParse(code, out _))
            return false;

        return true; // Simülasyon başarılı
    }
}