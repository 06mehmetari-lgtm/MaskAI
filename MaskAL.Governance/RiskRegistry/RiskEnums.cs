namespace MaskAL.Governance.RiskRegistry;

/// <summary>
/// Riskin ciddiyet seviyesi.
/// Skor hesaplamasında çarpan olarak kullanılır.
/// </summary>
public enum RiskSeverity
{
    /// <summary>
    /// Göz ardı edilebilir. İşleyişi durdurmaz.
    /// </summary>
    Low = 1,

    /// <summary>
    /// İzlenmesi gerekir. Operasyonel yavaşlamaya neden olabilir.
    /// </summary>
    Medium = 2,

    /// <summary>
    /// Acil önlem gerekir. Finansal kayıp riski taşır.
    /// </summary>
    High = 3,

    /// <summary>
    /// Sistemi durdurur (Showstopper). Yasal ceza veya büyük itibar kaybı.
    /// </summary>
    Critical = 4
}

/// <summary>
/// Riskin kaynağı ve türü.
/// MaskAL'ın AI ve Finans doğasına uygun kategoriler.
/// </summary>
public enum RiskCategory
{
    /// <summary>
    /// Piyasa dalgalanmaları, likidite eksikliği.
    /// </summary>
    MarketFinancial,

    /// <summary>
    /// Sunucu çökmesi, bug, latency sorunları.
    /// </summary>
    Operational,

    /// <summary>
    /// KVKK, SPK, GDPR ihlalleri.
    /// </summary>
    RegulatoryCompliance,

    /// <summary>
    /// Siber saldırı, veri sızıntısı.
    /// </summary>
    CyberSecurity,

    /// <summary>
    /// AI modelinin halüsinasyon görmesi, bias (yanlılık) veya yanlış tahmin.
    /// </summary>
    AiModelReliability,

    /// <summary>
    /// Üçüncü parti API (Banka, Borsa) kesintileri.
    /// </summary>
    ThirdPartyDependency
}

/// <summary>
/// Riskin şu anki durumu.
/// </summary>
public enum RiskStatus
{
    Identified,     // Tespit edildi, henüz aksiyon alınmadı.
    Assessment,     // Değerlendiriliyor.
    Mitigated,      // Önlem alındı, risk düşürüldü.
    Accepted,       // Risk kabul edildi (Maliyet/Fayda dengesi).
    Closed          // Risk ortadan kalktı.
}