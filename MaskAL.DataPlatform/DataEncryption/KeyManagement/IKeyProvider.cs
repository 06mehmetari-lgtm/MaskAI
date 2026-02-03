using System.Threading.Tasks;

namespace MaskAL.DataPlatform.DataEncryption.KeyManagement;

/// <summary>
/// Şifreleme anahtarlarını (Master Key) yöneten arayüz.
/// </summary>
public interface IKeyProvider
{
    /// <summary>
    /// Geçerli aktif şifreleme anahtarını getirir.
    /// Anahtarlar düzenli olarak döndürülmelidir (Key Rotation).
    /// </summary>
    Task<byte[]> GetCurrentEncryptionKeyAsync();

    /// <summary>
    /// Anahtar versiyonuna göre eski anahtarı getirir (Eski verileri çözmek için).
    /// </summary>
    Task<byte[]> GetKeyByVersionAsync(string version);
}