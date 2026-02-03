using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MaskAL.Domain.News.Domain.NewsAggregation.Entities;

namespace MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.Services;

/// <summary>
/// Dış kaynaklardan haber verisi toplamak için kullanılan temel servis arayüzü.
/// </summary>
public interface INewsFetcher
{
    /// <summary>
    /// Servisin haber çektiği kaynağın adı (Örn: "Reuters", "Bloomberg", "Twitter").
    /// </summary>
    string SourceName { get; }

    /// <summary>
    /// Kaynaktaki en son haberleri asenkron olarak çeker.
    /// </summary>
    /// <param name="limit">Çekilecek maksimum haber sayısı.</param>
    /// <param name="ct">İşlem iptal token'ı.</param>
    /// <returns>Haber makaleleri listesi.</returns>
    Task<IEnumerable<NewsArticle>> FetchLatestNewsAsync(int limit = 20, CancellationToken ct = default);

    /// <summary>
    /// Belirli bir anahtar kelime veya sembol ile ilgili haberleri arar.
    /// </summary>
    /// <param name="query">Arama terimi (Örn: "BTC", "Enflasyon").</param>
    /// <param name="ct">İşlem iptal token'ı.</param>
    Task<IEnumerable<NewsArticle>> SearchNewsAsync(string query, CancellationToken ct = default);

    /// <summary>
    /// Servisin aktif olup olmadığını kontrol eder (Sağlık kontrolü).
    /// </summary>
    Task<bool> IsAvailableAsync();
}