namespace MaskAL.Edge.AuditEdge;

/// <summary>
/// Edge seviyesinde audit kayıtlarının önem derecelerini tanımlar.
/// 
/// NEDEN: KVKK/GDPR uyumu ve güvenlik izleme için farklı seviyelerde
/// loglama yapılması gerekir. SPK denetimlerinde "kim, ne zaman, ne yaptı?"
/// sorularına cevap verebilmek için bu seviyeler kritiktir.
/// </summary>
public enum EdgeAuditLevel
{
    /// <summary>
    /// Bilgi amaçlı - Normal operasyon logları
    /// Örnek: Başarılı authentication, route resolve
    /// </summary>
    Info = 0,

    /// <summary>
    /// Uyarı - Dikkat gerektiren durumlar
    /// Örnek: Rate limit yaklaşıyor, deprecated API kullanımı
    /// </summary>
    Warning = 1,

    /// <summary>
    /// Güvenlik - Güvenlik ile ilgili olaylar
    /// Örnek: Failed auth attempt, WAF rule triggered
    /// </summary>
    Security = 2,

    /// <summary>
    /// Kritik - Acil müdahale gerektiren durumlar
    /// Örnek: DDoS tespit, brute force saldırı
    /// </summary>
    Critical = 3
}
