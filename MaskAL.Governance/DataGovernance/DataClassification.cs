namespace MaskAL.Governance.DataGovernance;

/// <summary>
/// Verinin hassasiyet seviyesi.
/// Erişim kontrolü (ABAC) bu seviyeye göre yapılır.
/// </summary>
public enum DataSensitivity
{
    /// <summary>
    /// Herkese açık (Borsa fiyatları, KAP haberleri).
    /// </summary>
    Public = 0,

    /// <summary>
    /// Şirket içi operasyonel veriler (Loglar, metrikler).
    /// </summary>
    Internal = 1,

    /// <summary>
    /// Müşteri verileri, işlem geçmişi (KVKK/GDPR kapsamı).
    /// </summary>
    Confidential = 2,

    /// <summary>
    /// Çok gizli (Private Key, Admin şifreleri, kaynak kodlar).
    /// </summary>
    Restricted = 3
}

/// <summary>
/// Verinin hangi iş alanına (Domain) ait olduğu.
/// DDD yapısındaki mikroservislerle eşleşir.
/// </summary>
public enum DataDomain
{
    MarketData,     // Fiyat, Hacim
    CustomerData,   // KYC, Profil
    TradingData,    // Emirler, İşlemler
    PortfolioData,  // Varlıklar
    RiskData,       // Skorlar, Limitler
    SystemLogs      // Audit, Error
}