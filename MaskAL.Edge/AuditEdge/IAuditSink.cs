namespace MaskAL.Edge.AuditEdge;

/// <summary>
/// Audit kayıtlarının gönderileceği hedef interface.
/// 
/// NEDEN: Farklı ortamlarda farklı hedeflere log göndermek isteyebiliriz:
/// - Development: Console, File
/// - Production: Elasticsearch, Azure Application Insights, Kafka
/// 
/// Bu interface sayesinde hedef değişse bile kodumuz değişmez (DIP - Dependency Inversion Principle)
/// </summary>
public interface IAuditSink
{
    /// <summary>
    /// Tek bir audit kaydını async olarak gönderir
    /// </summary>
    /// <param name="record">Gönderilecek audit kaydı</param>
    /// <param name="cancellationToken">İptal token</param>
    Task WriteAsync(EdgeAuditRecord record, CancellationToken cancellationToken = default);

    /// <summary>
    /// Toplu audit kaydı gönderimi - yüksek trafik senaryoları için
    /// Performans için batch işlem tercih edilmeli
    /// </summary>
    /// <param name="records">Gönderilecek audit kayıtları</param>
    /// <param name="cancellationToken">İptal token</param>
    Task WriteBatchAsync(IEnumerable<EdgeAuditRecord> records, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sink'in sağlıklı çalışıp çalışmadığını kontrol eder
    /// Health check endpoint'lerinde kullanılır
    /// </summary>
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Console'a yazan basit sink implementasyonu - Development için
/// 
/// ÖNEMLİ: Production'da ASLA kullanılmamalı!
/// Gerçek implementasyon için Elasticsearch veya benzeri kullanılmalı.
/// </summary>
public sealed class ConsoleAuditSink : IAuditSink
{
    public Task WriteAsync(EdgeAuditRecord record, CancellationToken cancellationToken = default)
    {
        var levelColor = record.Level switch
        {
            EdgeAuditLevel.Info => ConsoleColor.White,
            EdgeAuditLevel.Warning => ConsoleColor.Yellow,
            EdgeAuditLevel.Security => ConsoleColor.Red,
            EdgeAuditLevel.Critical => ConsoleColor.DarkRed,
            _ => ConsoleColor.Gray
        };

        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = levelColor;

        Console.WriteLine($"[{record.Timestamp:HH:mm:ss.fff}] [{record.Level}] " +
                         $"{record.HttpMethod} {record.Route} - " +
                         $"{(record.IsAllowed ? "ALLOWED" : $"DENIED ({record.DenialReason})")} - " +
                         $"IP: {record.ClientIp} - RequestId: {record.RequestId}");

        Console.ForegroundColor = originalColor;

        return Task.CompletedTask;
    }

    public async Task WriteBatchAsync(IEnumerable<EdgeAuditRecord> records, CancellationToken cancellationToken = default)
    {
        foreach (var record in records)
        {
            await WriteAsync(record, cancellationToken);
        }
    }

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}
