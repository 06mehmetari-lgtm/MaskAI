using System.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace MaskAL.Edge.AuditEdge;

/// <summary>
/// Edge katmanına giren TÜM trafiği denetleyen ana middleware.
/// 
/// NEDEN: Zero Trust mimarisinde her şey loglanır.
/// "Kim geldi, nereden geldi, ne yaptı, ne kadar sürdü" sorularına
/// bu middleware sayesinde cevap verebiliriz.
/// 
/// SIRALAMA: Bu middleware pipeline'da İLK sırada olmalı!
/// Böylece diğer tüm middleware'lerin sonuçlarını da kaydedebilir.
/// </summary>
public sealed class EdgeAuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IAuditSink _auditSink;

    public EdgeAuditMiddleware(RequestDelegate next, IAuditSink auditSink)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Zamanlama başlat
        var stopwatch = Stopwatch.StartNew();

        // Request ID oluştur veya mevcut olanı al
        var requestId = context.Request.Headers["X-Request-Id"].FirstOrDefault()
                       ?? Guid.NewGuid().ToString("N");

        // Response header'a ekle (tracing için)
        context.Response.Headers["X-Request-Id"] = requestId;

        // Client IP'yi al (proxy arkasındaysa X-Forwarded-For'dan)
        var clientIp = GetClientIp(context);
        var originalIp = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();

        // Audit kaydını başlat
        var auditRecord = new EdgeAuditRecord
        {
            RequestId = requestId,
            ClientIp = clientIp,
            OriginalClientIp = originalIp,
            Route = context.Request.Path.Value ?? "/",
            HttpMethod = context.Request.Method,
            UserAgent = context.Request.Headers["User-Agent"].FirstOrDefault(),
            IsAllowed = true, // Default - diğer middleware'ler değiştirebilir
            SourceMiddleware = nameof(EdgeAuditMiddleware)
        };

        // Context'e audit record'u ekle - diğer middleware'ler erişebilsin
        context.Items["EdgeAuditRecord"] = auditRecord;
        context.Items["EdgeRequestId"] = requestId;

        try
        {
            // Pipeline'ı çalıştır
            await _next(context);

            // Sonuçları güncelle
            stopwatch.Stop();

            // Diğer middleware'ler record'u güncelleyebilir
            var finalRecord = context.Items["EdgeAuditRecord"] as EdgeAuditRecord ?? auditRecord;

            // Son durumu kaydet
            var completedRecord = finalRecord with
            {
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                ResponseStatusCode = context.Response.StatusCode,
                UserId = context.Items["EdgeUserId"] as string,
                ClientId = context.Items["EdgeClientId"] as string
            };

            await _auditSink.WriteAsync(completedRecord);
        }
        catch (Exception ex)
        {
            // Hata durumunda da logla
            stopwatch.Stop();

            var errorRecord = auditRecord with
            {
                IsAllowed = false,
                DenialReason = $"UnhandledException: {ex.GetType().Name}",
                Level = EdgeAuditLevel.Critical,
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                ResponseStatusCode = 500,
                Metadata = new Dictionary<string, string>
                {
                    ["ExceptionType"] = ex.GetType().FullName ?? ex.GetType().Name,
                    ["ExceptionMessage"] = ex.Message
                }
            };

            await _auditSink.WriteAsync(errorRecord);

            throw; // Exception'ı yeniden fırlat
        }
    }

    /// <summary>
    /// Client IP'yi çözümler - proxy/load balancer arkasındaki gerçek IP'yi almaya çalışır
    /// </summary>
    private static string GetClientIp(HttpContext context)
    {
        // Önce X-Forwarded-For header'ına bak
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // İlk IP gerçek client IP'sidir
            var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (ips.Length > 0)
            {
                return ips[0];
            }
        }

        // X-Real-IP header'ına bak (nginx)
        var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp;
        }

        // Doğrudan bağlantı IP'si
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}

/// <summary>
/// EdgeAuditMiddleware için extension method
/// </summary>
public static class EdgeAuditMiddlewareExtensions
{
    /// <summary>
    /// Audit middleware'ini pipeline'a ekler
    /// DİKKAT: İlk sırada eklenmeli!
    /// </summary>
    public static IApplicationBuilder UseEdgeAudit(this IApplicationBuilder app)
    {
        return app.UseMiddleware<EdgeAuditMiddleware>();
    }
}
