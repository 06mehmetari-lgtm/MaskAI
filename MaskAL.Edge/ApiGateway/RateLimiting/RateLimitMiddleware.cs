using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MaskAL.Edge.AuditEdge;

namespace MaskAL.Edge.ApiGateway.RateLimiting;

/// <summary>
/// Rate limiting middleware - sliding window algorithm.
/// </summary>
public sealed class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitMiddleware> _logger;
    private readonly IRateLimitPolicy _policy;
    private readonly ConcurrentDictionary<string, RateLimitEntry> _counters = new();

    public RateLimitMiddleware(RequestDelegate next, ILogger<RateLimitMiddleware> logger, IRateLimitPolicy? policy = null)
    {
        _next = next; _logger = logger;
        _policy = policy ?? new DefaultRateLimitPolicy();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientId = GetClientId(context);
        var clientType = context.Items["EdgeClientType"] as string ?? "default";
        var route = context.Request.Path.Value ?? "/";

        var rule = _policy.GetRule(clientType, route);
        if (rule == null) { await _next(context); return; }

        var entry = _counters.GetOrAdd(clientId, _ => new RateLimitEntry());
        lock (entry) { entry.CleanOldRequests(rule.TimeWindow); entry.Requests.Add(DateTime.UtcNow); }

        var result = _policy.CheckLimit(clientId, rule, entry.Requests.Count);

        context.Response.Headers["X-RateLimit-Limit"] = result.Limit.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = Math.Max(0, result.Remaining).ToString();

        if (!result.IsAllowed)
        {
            await HandleRateLimitExceeded(context, result, rule);
            return;
        }
        await _next(context);
    }

    private static string GetClientId(HttpContext ctx) =>
        ctx.Items["EdgeUserId"] as string ?? ctx.Items["EdgeClientId"] as string ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private async Task HandleRateLimitExceeded(HttpContext ctx, RateLimitResult result, RateLimitRule rule)
    {
        _logger.LogWarning("Rate limit exceeded for client, rule: {Rule}", rule.RuleId);

        if (ctx.Items["EdgeAuditRecord"] is EdgeAuditRecord audit)
            ctx.Items["EdgeAuditRecord"] = audit with { IsAllowed = false, DenialReason = "RateLimitExceeded", Level = EdgeAuditLevel.Warning };

        ctx.Response.StatusCode = 429;
        ctx.Response.Headers.RetryAfter = ((int)result.RetryAfter.TotalSeconds).ToString();
        await ctx.Response.WriteAsJsonAsync(new { error = "too_many_requests", retry_after = (int)result.RetryAfter.TotalSeconds });
    }

    private sealed class RateLimitEntry
    {
        public List<DateTime> Requests { get; } = new();
        public void CleanOldRequests(TimeSpan window) => Requests.RemoveAll(t => DateTime.UtcNow - t > window);
    }
}

public static class RateLimitMiddlewareExtensions
{
    public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder app) => app.UseMiddleware<RateLimitMiddleware>();
}
