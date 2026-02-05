using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MaskAL.Edge.ApiGateway.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private static readonly ConcurrentDictionary<string, (int Count, DateTime WindowStart)> _requests = new();
    
    // Config: 1000 requests per minute per IP (Relaxed for Development)
    private const int Limit = 1000;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public RateLimitingMiddleware(RequestDelegate next, ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Simple IP based rate limiting
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        // Bypass for localhost to avoid lockouts during development
        if (ip == "::1" || ip == "127.0.0.1")
        {
            await _next(context);
            return;
        }

        var key = $"{ip}";

        var now = DateTime.UtcNow;
        _requests.AddOrUpdate(key, (1, now), (k, entry) =>
        {
            if (now - entry.WindowStart > Window)
                return (1, now); // Reset window
            return (entry.Count + 1, entry.WindowStart);
        });

        if (_requests.TryGetValue(key, out var entry) && entry.Count > Limit)
        {
            _logger.LogWarning($"Rate limit exceeded for {ip}. Count: {entry.Count}");
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.Response.WriteAsync("Rate limit exceeded. Try again later.");
            return;
        }

        await _next(context);
    }
}
