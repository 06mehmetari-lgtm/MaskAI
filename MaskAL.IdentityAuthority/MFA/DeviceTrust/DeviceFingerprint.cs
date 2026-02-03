namespace MaskAL.IdentityAuthority.MFA.DeviceTrust;

public record DeviceFingerprint
{
    public string DeviceId { get; init; }      // Cihazın benzersiz ID'si
    public string UserAgent { get; init; }     // Tarayıcı bilgisi
    public string OsVersion { get; init; }     // İşletim sistemi
    public string ScreenResolution { get; init; }
    public string TimeZone { get; init; }

    // Cihaz güvenli mi? (Root/Jailbreak yapılmış mı?)
    public bool IsDeviceRooted { get; init; }
}

public class DeviceTrustService
{
    public bool IsKnownDevice(string userId, DeviceFingerprint currentDevice)
    {
        // Veritabanından kullanıcının bilinen cihazlarını çek
        // Eğer özellikler uyuşuyorsa "Tanıdık Cihaz" (MFA sorma)
        // Uyuşmuyorsa "Yeni Cihaz" (MFA zorunlu)

        if (currentDevice.IsDeviceRooted)
        {
            // Rootlu cihaz finansal risk taşır, işlemi reddet.
            throw new UnauthorizedAccessException("Güvenliği kırılmış cihazdan işlem yapılamaz.");
        }

        return true;
    }
}