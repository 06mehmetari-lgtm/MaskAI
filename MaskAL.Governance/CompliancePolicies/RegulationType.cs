namespace MaskAL.Governance.CompliancePolicies;

/// <summary>
/// MaskAL platformunun uymakla yükümlü olduğu regülasyon otoriteleri ve türleri.
/// </summary>
public enum RegulationType
{
    /// <summary>
    /// Sermaye Piyasası Kurulu (Türkiye) mevzuatları.
    /// </summary>
    SPK_CapitalMarkets = 1,

    /// <summary>
    /// Borsa İstanbul işlem kuralları (Örn: Devre kesici, emir iptal limitleri).
    /// </summary>
    BIST_TradingRules = 2,

    /// <summary>
    /// Mali Suçları Araştırma Kurulu (Kara Para Aklama / AML).
    /// </summary>
    MASAK_AntiMoneyLaundering = 3,

    /// <summary>
    /// Kişisel Verilerin Korunması Kanunu (Türkiye).
    /// </summary>
    KVKK_Privacy = 4,

    /// <summary>
    /// Avrupa Birliği Genel Veri Koruma Tüzüğü (Yurt dışı kullanıcıları için).
    /// </summary>
    GDPR_Privacy = 5,

    /// <summary>
    /// Piyasa Bozucu Eylemler (Market Manipulation / Insider Trading).
    /// </summary>
    MarketAbuse = 6,

    /// <summary>
    /// Yapay Zeka Yasası (EU AI Act veya yerel düzenlemeler).
    /// </summary>
    AI_Ethics_Regulation = 7
}