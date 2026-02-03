using System;
using System.Collections.Generic;

namespace MaskAL.Domain.News.Domain.EventDrivenSignals.KapIntegration.ValueObjects;

/// <summary>
/// KAP bildirim türlerini ve bunların stratejik önemini temsil eden Değer Nesnesi.
/// </summary>
public record AnnouncementType
{
    public string Name { get; init; }
    public int ImportanceLevel { get; init; } // 1 (Düşük) - 5 (Kritik)
    public bool ShouldTriggerSignal { get; init; }

    private AnnouncementType(string name, int importance, bool shouldTrigger)
    {
        Name = name;
        ImportanceLevel = importance;
        ShouldTriggerSignal = shouldTrigger;
    }

    // --- Hazır Tanımlı Kritik Türler ---

    /// <summary>
    /// Yeni İş İlişkisi: Genellikle fiyatı yukarı çeken en güçlü sinyallerdendir.
    /// </summary>
    public static AnnouncementType NewContract => new("Yeni İş İlişkisi", 5, true);

    /// <summary>
    /// Finansal Rapor: Bilanço ve gelir tabloları.
    /// </summary>
    public static AnnouncementType FinancialReport => new("Finansal Rapor", 5, true);

    /// <summary>
    /// Pay Geri Alımı: Şirketin kendi hissesine güvendiğini gösterir.
    /// </summary>
    public static AnnouncementType Buyback => new("Pay Geri Alımı", 4, true);

    /// <summary>
    /// Sermaye Artırımı: Bedelli veya Bedelsiz sermaye hareketleri.
    /// </summary>
    public static AnnouncementType CapitalIncrease => new("Sermaye Artırımı", 4, true);

    /// <summary>
    /// Genel Kurul: Şirket yönetimi ile ilgili idari kararlar.
    /// </summary>
    public static AnnouncementType GeneralAssembly => new("Genel Kurul", 2, false);

    /// <summary>
    /// Diğer: Önem derecesi düşük genel açıklamalar.
    /// </summary>
    public static AnnouncementType Other => new("Diğer", 1, false);

    /// <summary>
    /// Ham metinden uygun kategoriyi bulmaya çalışan yardımcı metod.
    /// </summary>
    public static AnnouncementType FromSubject(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject)) return Other;

        var lowerSubject = subject.ToLowerInvariant();

        if (lowerSubject.Contains("yeni iş") || lowerSubject.Contains("ihale")) return NewContract;
        if (lowerSubject.Contains("bilanço") || lowerSubject.Contains("finansal rapor")) return FinancialReport;
        if (lowerSubject.Contains("geri alım")) return Buyback;
        if (lowerSubject.Contains("sermaye")) return CapitalIncrease;
        if (lowerSubject.Contains("genel kurul")) return GeneralAssembly;

        return Other;
    }
}