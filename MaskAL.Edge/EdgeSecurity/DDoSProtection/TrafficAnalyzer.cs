using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MaskAL.Edge.AuditEdge;

namespace MaskAL.Edge.EdgeSecurity.DDoSProtection;

/// <summary>
/// Real-time trafik analiz ve DDoS tespit servisi.
/// 
/// ÇALIŞMA PRENSİBİ:
/// 1. Her request için IP bazlı counter tut
/// 2. Sliding window ile rate hesapla
/// 3. Threshold aşımlarını tespit et
/// 4. Soft/hard ban uygula
/// 
/// MEMORY YÖNETİMİ: Background task ile eski kayıtları temizle
/// </summary>
public sealed class TrafficAnalyzer : IDisposable
{
    private readonly ILogger<TrafficAnalyzer> _logger;
    private readonly DdosPolicy _policy;
    private readonly ConcurrentDictionary<string, IpDdosStatus> _ipStatuses;
    private readonly Timer _cleanupTimer;
    private long _totalRequestsLastSecond;
    private DateTime _lastSecondReset = DateTime.UtcNow;

    public TrafficAnalyzer(ILogger<TrafficAnalyzer> logger, DdosPolicy? policy = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _policy = policy ?? new DdosPolicy();
        _ipStatuses = new ConcurrentDictionary<string, IpDdosStatus>();

        // Her 10 saniyede eski kayıtları temizle
        _cleanupTimer = new Timer(CleanupOldEntries, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// Gelen isteği analiz et
    /// </summary>
    public DdosAnalysisResult Analyze(string ipAddress)
    {
        if (!_policy.IsEnabled)
        {
            return DdosAnalysisResult.Skip();
        }

        // Whitelist kontrolü
        if (IsWhitelisted(ipAddress))
        {
            return DdosAnalysisResult.Whitelisted();
        }

        // Blacklist kontrolü
        if (IsBlacklisted(ipAddress))
        {
            return DdosAnalysisResult.Blocked(DdosDetectionResult.Banned, "IP is blacklisted");
        }

        // IP status'ünü al veya oluştur
        var status = _ipStatuses.GetOrAdd(ipAddress, ip => new IpDdosStatus { IpAddress = ip });

        // Mevcut ban kontrolü
        if (status.IsBanned)
        {
            return DdosAnalysisResult.Blocked(
                status.IsHardBanned ? DdosDetectionResult.Banned : DdosDetectionResult.RateLimitExceeded,
                $"IP banned until {status.BannedUntil:HH:mm:ss}");
        }

        var now = DateTime.UtcNow;

        // Counter'ları güncelle
        UpdateCounters(status, now);

        // Rate limit kontrolü
        var detectionResult = CheckRateLimits(status);

        if (detectionResult != DdosDetectionResult.Clean)
        {
            ApplyBan(status, detectionResult, now);
            return DdosAnalysisResult.Blocked(detectionResult, GetBlockReason(detectionResult));
        }

        // Global rate limit kontrolü
        if (Interlocked.Increment(ref _totalRequestsLastSecond) > _policy.MaxRequestsPerSecondTotal)
        {
            return DdosAnalysisResult.Blocked(DdosDetectionResult.RateLimitExceeded, "System overloaded");
        }

        // Şüpheli trafik kontrolü (threshold'un %80'ine yaklaşmış)
        if (status.RequestCountLastSecond > _policy.MaxRequestsPerSecondPerIp * 0.8)
        {
            return new DdosAnalysisResult
            {
                IsAllowed = true,
                DetectionResult = DdosDetectionResult.Suspicious,
                Message = "Approaching rate limit"
            };
        }

        return DdosAnalysisResult.Clean();
    }

    private void UpdateCounters(IpDdosStatus status, DateTime now)
    {
        // Son istekten bu yana geçen süre
        var timeSinceLastRequest = now - status.LastRequestTime;

        // 1 saniyeden fazla geçtiyse saniye counter'ını sıfırla
        if (timeSinceLastRequest.TotalSeconds >= 1)
        {
            status.RequestCountLastSecond = 1;
        }
        else
        {
            status.RequestCountLastSecond++;
        }

        // 1 dakikadan fazla geçtiyse dakika counter'ını sıfırla
        if (timeSinceLastRequest.TotalMinutes >= 1)
        {
            status.RequestCountLastMinute = 1;
        }
        else
        {
            status.RequestCountLastMinute++;
        }

        // Burst detection için son bağlantıları tut
        status.RecentConnections.Add(now);

        // Son 1 saniyelik bağlantıları tut
        status.RecentConnections.RemoveAll(t => (now - t).TotalSeconds > 1);

        status.LastRequestTime = now;
    }

    private DdosDetectionResult CheckRateLimits(IpDdosStatus status)
    {
        // Burst kontrolü
        if (status.RecentConnections.Count > _policy.ConnectionBurstLimit)
        {
            return DdosDetectionResult.BurstDetected;
        }

        // Saniye bazlı rate limit
        if (status.RequestCountLastSecond > _policy.MaxRequestsPerSecondPerIp)
        {
            return DdosDetectionResult.RateLimitExceeded;
        }

        // Dakika bazlı rate limit
        if (status.RequestCountLastMinute > _policy.MaxRequestsPerMinutePerIp)
        {
            return DdosDetectionResult.RateLimitExceeded;
        }

        return DdosDetectionResult.Clean;
    }

    private void ApplyBan(IpDdosStatus status, DdosDetectionResult result, DateTime now)
    {
        status.SoftBanCount++;

        if (status.SoftBanCount >= _policy.SoftBanCountBeforeHardBan)
        {
            // Hard ban
            status.IsHardBanned = true;
            status.BannedUntil = now.Add(_policy.BanDuration);

            _logger.LogWarning(
                "DDoS: HARD BAN applied to IP {IP} for {Duration}. Reason: {Reason}",
                status.IpAddress, _policy.BanDuration, result);
        }
        else
        {
            // Soft ban
            status.BannedUntil = now.Add(_policy.SoftBanDuration);

            _logger.LogInformation(
                "DDoS: Soft ban applied to IP {IP} for {Duration}. Count: {Count}/{Max}",
                status.IpAddress, _policy.SoftBanDuration, status.SoftBanCount, _policy.SoftBanCountBeforeHardBan);
        }
    }

    private bool IsWhitelisted(string ipAddress)
    {
        return _policy.WhitelistedIpRanges.Any(range => IpRangeHelper.IsInRange(ipAddress, range));
    }

    private bool IsBlacklisted(string ipAddress)
    {
        return _policy.BlacklistedIpRanges.Any(range => IpRangeHelper.IsInRange(ipAddress, range));
    }

    private static string GetBlockReason(DdosDetectionResult result) => result switch
    {
        DdosDetectionResult.RateLimitExceeded => "Rate limit exceeded",
        DdosDetectionResult.BurstDetected => "Connection burst detected",
        DdosDetectionResult.Banned => "IP has been banned",
        _ => "Policy violation"
    };

    private void CleanupOldEntries(object? state)
    {
        var now = DateTime.UtcNow;

        // 5 dakikadır istek gelmemiş IP'leri temizle
        var oldKeys = _ipStatuses
            .Where(kvp => (now - kvp.Value.LastRequestTime).TotalMinutes > 5)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in oldKeys)
        {
            _ipStatuses.TryRemove(key, out _);
        }

        // Global counter'ı sıfırla (her saniye)
        if ((now - _lastSecondReset).TotalSeconds >= 1)
        {
            Interlocked.Exchange(ref _totalRequestsLastSecond, 0);
            _lastSecondReset = now;
        }
    }

    public void Dispose()
    {
        _cleanupTimer.Dispose();
    }
}

/// <summary>
/// DDoS analiz sonucu
/// </summary>
public sealed class DdosAnalysisResult
{
    public bool IsAllowed { get; init; }
    public DdosDetectionResult DetectionResult { get; init; }
    public string? Message { get; init; }

    public static DdosAnalysisResult Clean() => new()
    {
        IsAllowed = true,
        DetectionResult = DdosDetectionResult.Clean
    };

    public static DdosAnalysisResult Whitelisted() => new()
    {
        IsAllowed = true,
        DetectionResult = DdosDetectionResult.Whitelisted
    };

    public static DdosAnalysisResult Skip() => new()
    {
        IsAllowed = true,
        DetectionResult = DdosDetectionResult.Clean,
        Message = "DDoS protection disabled"
    };

    public static DdosAnalysisResult Blocked(DdosDetectionResult result, string message) => new()
    {
        IsAllowed = false,
        DetectionResult = result,
        Message = message
    };
}

/// <summary>
/// DDoS protection middleware
/// </summary>
public sealed class DdosProtectionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly TrafficAnalyzer _analyzer;
    private readonly ILogger<DdosProtectionMiddleware> _logger;

    public DdosProtectionMiddleware(
        RequestDelegate next,
        TrafficAnalyzer analyzer,
        ILogger<DdosProtectionMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var result = _analyzer.Analyze(clientIp);

        if (!result.IsAllowed)
        {
            await HandleBlocked(context, result);
            return;
        }

        // Şüpheli trafik ise header ekle (client bilgilendir)
        if (result.DetectionResult == DdosDetectionResult.Suspicious)
        {
            context.Response.Headers["X-RateLimit-Warning"] = "Approaching limit";
        }

        await _next(context);
    }

    private async Task HandleBlocked(HttpContext context, DdosAnalysisResult result)
    {
        _logger.LogWarning("DDoS protection blocked request from {IP}: {Message}",
            context.Connection.RemoteIpAddress, result.Message);

        // Audit kaydını güncelle
        if (context.Items["EdgeAuditRecord"] is EdgeAuditRecord auditRecord)
        {
            context.Items["EdgeAuditRecord"] = auditRecord with
            {
                IsAllowed = false,
                DenialReason = $"DDoS: {result.Message}",
                Level = result.DetectionResult == DdosDetectionResult.Banned
                    ? EdgeAuditLevel.Critical
                    : EdgeAuditLevel.Security,
                SourceMiddleware = nameof(DdosProtectionMiddleware)
            };
        }

        context.Response.StatusCode = 429;
        context.Response.Headers.RetryAfter = "60";
        await context.Response.WriteAsJsonAsync(new
        {
            error = "too_many_requests",
            message = result.Message,
            retry_after = 60
        });
    }
}

/// <summary>
/// DDoS middleware extension
/// </summary>
public static class DdosProtectionMiddlewareExtensions
{
    public static IApplicationBuilder UseDdosProtection(this IApplicationBuilder app)
    {
        return app.UseMiddleware<DdosProtectionMiddleware>();
    }
}
