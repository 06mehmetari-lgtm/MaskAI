using System;

namespace MaskAL.Domain.News.Domain.SocialMediaFeed.Entities;

/// <summary>
/// Sosyal medya platformlarından (X, Reddit, vb.) toplanan paylaşımları temsil eden varlık.
/// </summary>
public class SocialPost
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Paylaşımın yapıldığı platform (Örn: "X", "Reddit", "Telegram").
    /// </summary>
    public string Platform { get; private set; }

    /// <summary>
    /// Paylaşımı yapan kullanıcının kullanıcı adı veya kimliği.
    /// </summary>
    public string AuthorHandle { get; private set; }

    /// <summary>
    /// Paylaşımın ham metni.
    /// </summary>
    public string Content { get; private set; }

    /// <summary>
    /// Platformdaki orijinal paylaşım ID'si (Mükerrer kaydı önlemek için).
    /// </summary>
    public string ExternalPostId { get; private set; }

    /// <summary>
    /// Paylaşımın orijinal yayınlanma tarihi.
    /// </summary>
    public DateTime PostedAt { get; private set; }

    /// <summary>
    /// Bizim sistemimize giriş tarihi.
    /// </summary>
    public DateTime IngestedAt { get; private set; } = DateTime.UtcNow;

    // Etkileşim Verileri (Sentiment ağırlığını belirlemek için kullanılır)
    public int LikeCount { get; private set; }
    public int RepostCount { get; private set; }

    /// <summary>
    /// Paylaşımın toplam etkileşim skoru.
    /// $$Score_{engagement} = LikeCount + (RepostCount \times 2)$$
    /// </summary>
    public int EngagementScore => LikeCount + (RepostCount * 2);

    public SocialPost(string platform, string authorHandle, string content, string externalPostId, DateTime postedAt)
    {
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Post içeriği boş olamaz.");

        Platform = platform;
        AuthorHandle = authorHandle;
        Content = content;
        ExternalPostId = externalPostId;
        PostedAt = postedAt;
    }

    /// <summary>
    /// Etkileşim sayılarını günceller (Zamanla değişebileceği için).
    /// </summary>
    public void UpdateMetrics(int likes, int reposts)
    {
        LikeCount = likes;
        RepostCount = reposts;
    }
}