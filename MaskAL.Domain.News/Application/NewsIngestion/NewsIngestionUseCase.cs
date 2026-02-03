using System;
using System.Threading.Tasks;
using MaskAL.Domain.News.Domain.NewsAggregation.Entities;
using MaskAL.Domain.News.Domain.NewsAggregation.Events;

namespace MaskAL.Domain.News.Application.NewsIngestion;

/// <summary>
/// Dış dünyadan gelen haberleri sisteme kabul eden (Ingestion) ana iş akışı.
/// </summary>
public class NewsIngestionUseCase
{
    // Gelecekte buraya Repository ve EventBus enjekte edilecek.
    // private readonly INewsRepository _repository;
    // private readonly IEventBus _eventBus;

    public async Task ExecuteAsync(string title, string content, string source, string externalId, DateTime publishedAt, string? relatedSymbol = null)
    {
        // 1. Gelen veriyi Domain Varlığına (Entity) dönüştür
        // Bu adımda verinin boş olup olmadığı gibi temel kontroller yapılır.
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            return; // Hatalı veya boş haberleri işleme alma
        }

        var article = new NewsArticle(
            title: title.Trim(),
            content: content.Trim(),
            source: source,
            externalId: externalId,
            publishedAt: publishedAt
        );

        // 2. Haberi Veritabanına kaydet (Persistence simülasyonu)
        // await _repository.AddAsync(article);
        Console.WriteLine($"[INGESTION] Yeni haber alındı: {article.Title} (Kaynak: {article.Source})");

        // 3. Haber Geldi Olayını (Integration Event) fırlat
        // Bu event sayesinde SentimentAnalysisUseCase otomatik olarak uyanır.
        var newsEvent = new NewsReceivedEvent
        {
            ArticleId = article.Id,
            Title = article.Title,
            Source = article.Source,
            RelatedSymbol = relatedSymbol,
            CorrelationId = Guid.NewGuid().ToString(),
            SourceService = "NewsIngestionService"
        };

        // await _eventBus.PublishAsync(newsEvent);

        await Task.CompletedTask;
    }
}