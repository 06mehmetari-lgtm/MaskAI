using System.Collections.Generic;
using System.Threading.Tasks;
using MaskAL.Domain.News.Domain.NewsAggregation.Entities;
using MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;

namespace MaskAL.Domain.News.Domain.SentimentScoring.Services;

/// <summary>
/// Haber ve sosyal medya içeriklerini analiz ederek piyasa duyarlılığını (Sentiment) 
/// hesaplayan uzman servis arayüzü.
/// </summary>
public interface ISentimentAnalyzer
{
    /// <summary>
    /// Verilen metnin duygu skorunu (Polarity, Confidence) hesaplar.
    /// </summary>
    /// <param name="text">Analiz edilecek metin.</param>
    /// <returns>Duygu skoru paketini döner.</returns>
    Task<SentimentScore> AnalyzeAsync(string text);

    /// <summary>
    /// Kaydedilmiş bir haberi (NewsArticle) tüm bağlamıyla (Kaynak, başlık vb.) analiz eder.
    /// </summary>
    /// <param name="article">Haber varlığı.</param>
    Task<SentimentScore> AnalyzeArticleAsync(NewsArticle article);

    /// <summary>
    /// Birden fazla haberin ortalama duygu skorunu hesaplar (Sektörel veya genel trend için).
    /// </summary>
    /// <param name="articles">Analiz edilecek haber listesi.</param>
    /// <returns>Ağırlıklı ortalama duygu skoru.</returns>
    Task<SentimentScore> CalculateAggregatedSentimentAsync(IEnumerable<NewsArticle> articles);

    /// <summary>
    /// Analiz sırasında kullanılan anahtar kelimelerin (Bullish/Bearish keywords) ağırlıklarını belirler.
    /// </summary>
    /// <param name="language">Dil (TR/EN).</param>
    IDictionary<string, double> GetSentimentWeights(string language);
}