using System;

namespace MaskAL.Domain.News.Domain.NewsAggregation.Entities
{
    public class NewsArticle
    {
        public Guid Id { get; private set; } = Guid.NewGuid();
        public string Title { get; private set; }
        public string Content { get; private set; }
        public string Source { get; private set; }
        public string ExternalId { get; private set; }
        public DateTime PublishedAt { get; private set; }

        public NewsArticle(string title, string content, string source, string externalId, DateTime publishedAt)
        {
            Title = title;
            Content = content;
            Source = source;
            ExternalId = externalId;
            PublishedAt = publishedAt;
        }
    }
}