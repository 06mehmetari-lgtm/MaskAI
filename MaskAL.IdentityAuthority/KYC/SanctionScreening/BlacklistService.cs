namespace MaskAL.IdentityAuthority.KYC.SanctionScreening;

public class BlacklistService
{
    // Örnek yasaklı listesi (Gerçekte veritabanından veya API'dan gelir)
    private readonly List<string> _globalSanctionList = new()
    {
        "OSAMA BIN LADEN",
        "PABLO ESCOBAR",
        "WALTER WHITE" // :)
    };

    /// <summary>
    /// Kullanıcının adı kara listede geçiyor mu?
    /// Fuzzy Search (Bulanık Arama) mantığı kullanılmalıdır (Ahmet -> Ahmed eşleşmesi).
    /// </summary>
    public bool IsUserBlacklisted(string fullName, string citizenId)
    {
        // Basit kontrol
        if (_globalSanctionList.Contains(fullName.ToUpperInvariant()))
        {
            return true; // YASAKLI!
        }

        // TC Kimlik kontrolü (Simülasyon)
        if (citizenId.StartsWith("11111")) // Örnek yasaklı pattern
        {
            return true;
        }

        return false;
    }
}