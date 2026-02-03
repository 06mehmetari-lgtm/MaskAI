namespace MaskAL.IdentityAuthority.KYC.AMLChecks;

public record UserProfile
{
    public int Age { get; init; }
    public string Country { get; init; }
    public string Occupation { get; init; } // Meslek
    public decimal EstimatedNetWorth { get; init; } // Tahmini mal varlığı
}

public class AmlRiskEngine
{
    /// <summary>
    /// Kullanıcının başlangıç risk skorunu hesaplar (0-100).
    /// Yüksek skor = Yüksek Risk.
    /// </summary>
    public int CalculateInitialRiskScore(UserProfile profile)
    {
        int riskScore = 0;

        // 1. Ülke Riski (Yüksek riskli ülkeler)
        var highRiskCountries = new[] { "TaxHaven_Cayman", "NorthKorea" };
        if (highRiskCountries.Contains(profile.Country))
        {
            riskScore += 50;
        }

        // 2. Meslek Riski (Siyasi Nüfuz Sahibi Kişiler - PEP)
        if (profile.Occupation == "Politician" || profile.Occupation == "GovernmentOfficial")
        {
            riskScore += 30; // PEP (Politically Exposed Person) riski
        }

        // 3. Yaş/Varlık Tutarsızlığı
        // 20 yaşında ve 10 Milyon dolar beyan ediyorsa şüphelidir.
        if (profile.Age < 25 && profile.EstimatedNetWorth > 10000000)
        {
            riskScore += 40;
        }

        return riskScore; // Toplam risk skoru
    }
}