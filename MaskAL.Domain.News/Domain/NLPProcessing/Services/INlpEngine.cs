using System.Threading.Tasks;
using MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;

namespace MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.NLPProcessing.Services;

/// <summary>
/// Haber metinlerini analiz ederek finansal çıkarımlar sağlayan 
/// Doğal Dil İşleme (NLP) motoru arayüzü.
/// </summary>
public interface INlpEngine
{
    /// <summary>
    /// Metnin genel duygu durumunu analiz eder (Polarity, Confidence vb.).
    /// </summary>
    /// <param name="text">Analiz edilecek ham metin veya haber içeriği.</param>
    /// <returns>Duygu skoru paketini döner.</returns>
    Task<SentimentScore> AnalyzeSentimentAsync(string text);

    /// <summary>
    /// Metin içerisinde geçen finansal varlıkları (Şirket isimleri, Tickerlar) tespit eder.
    /// </summary>
    /// <param name="text">Haber metni.</param>
    /// <returns>Tespit edilen sembol listesi (Örn: ["THYAO", "BTC"]).</returns>
    Task<IEnumerable<string>> ExtractEntitiesAsync(string text);

    /// <summary>
    /// Uzun haber metinlerini trading motorunun hızlıca işleyebileceği bir özet haline getirir.
    /// </summary>
    Task<string> SummarizeTextAsync(string text, int maxSentences = 3);

    /// <summary>
    /// Haberin dilini tespit eder (Türkçe/İngilizce ayrımı için).
    /// </summary>
    Task<string> DetectLanguageAsync(string text);

    /// <summary>
    /// Motorun çalışma maliyetini veya hızını belirleyen model seviyesi (Örn: "GPT-4", "Fast-BERT").
    /// </summary>
    string ModelName { get; }
}