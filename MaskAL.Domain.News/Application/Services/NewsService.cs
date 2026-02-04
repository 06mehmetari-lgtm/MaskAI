using MaskAL.Domain.News.Domain.NewsAggregation.Entities;
using MaskAL.Domain.News.Infrastructure.NewsProviders;
using MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.Services;

namespace MaskAL.Domain.News.Application.Services;

/// <summary>
/// Domain dışına haber sağlayan servis.
/// </summary>
public class NewsService
{
    private readonly IEnumerable<INewsFetcher> _newsFetchers;

    public NewsService(IEnumerable<INewsFetcher> newsFetchers)
    {
        _newsFetchers = newsFetchers;
    }

    /// <summary>
    /// Tüm kayıtlı haber kaynaklarından piyasa, ekonomi ve savaş gibi kritik haberleri getirir.
    /// </summary>
    public async Task<IEnumerable<NewsArticle>> GetMarketNewsAsync(CancellationToken ct = default)
    {
        var allNews = new List<NewsArticle>();

        // Tüm provider'lardan eş zamanlı çekebilirdik, şimdilik sırayla çekelim.
        foreach (var fetcher in _newsFetchers)
        {
            var news = await fetcher.FetchLatestNewsAsync(10, ct);
            allNews.AddRange(news);
        }

        // Tarihe göre yeniden eskiye sırala
        return allNews.OrderByDescending(x => x.PublishedAt);
    }
}
