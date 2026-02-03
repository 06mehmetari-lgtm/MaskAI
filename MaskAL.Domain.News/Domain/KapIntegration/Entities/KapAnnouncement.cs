using System;

namespace MaskAL.Domain.News.Domain.EventDrivenSignals.KapIntegration.Entities;

/// <summary>
/// Kamuyu Aydınlatma Platformu (KAP) üzerinden gelen resmi bildirimleri temsil eden varlık.
/// </summary>
public class KapAnnouncement
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Bildirimi yapan şirketin borsa kodu (Örn: THYAO, SASA).
    /// </summary>
    public string CompanyTicker { get; private set; }

    /// <summary>
    /// Bildirim konusu (Örn: Yeni İş İlişkisi, Kar Payı Dağıtımı).
    /// </summary>
    public string Subject { get; private set; }

    /// <summary>
    /// Bildirimin tam metni. Sentiment analizi bu alan üzerinden yapılır.
    /// </summary>
    public string Content { get; private set; }

    /// <summary>
    /// Bildirimin KAP sisteminde yayınlandığı resmi tarih ve saat.
    /// </summary>
    public DateTime PublishDate { get; private set; }

    /// <summary>
    /// Bildirim tipi: "Material" (Özel Durum), "Financial" (Finansal Rapor) vb.
    /// </summary>
    public string DisclosureType { get; private set; }

    /// <summary>
    /// Bildirimin sistem tarafından işlenip işlenmediği bilgisi.
    /// </summary>
    public bool IsProcessed { get; private set; } = false;

    public KapAnnouncement(string companyTicker, string subject, string content, string disclosureType, DateTime publishDate)
    {
        if (string.IsNullOrWhiteSpace(companyTicker)) throw new ArgumentException("Şirket kodu boş olamaz.");

        CompanyTicker = companyTicker.ToUpperInvariant();
        Subject = subject;
        Content = content;
        DisclosureType = disclosureType;
        PublishDate = publishDate;
    }

    /// <summary>
    /// Bildirim işlendiğinde durumunu günceller.
    /// </summary>
    public void MarkAsProcessed()
    {
        IsProcessed = true;
    }
}