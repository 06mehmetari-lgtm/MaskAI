using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MaskAL.Edge.AuditEdge;

namespace MaskAL.Edge.ApiGateway.Throttling;

/// <summary>
/// Throttle middleware - eşzamanlı istek kontrolü (SemaphoreSlim kullanır).
/// </summary>
public sealed class ThrottleMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ThrottleMiddleware> _logger;
    private readonly SemaphoreSlim _globalSemaphore;
    private readonly ThrottleRule _rule;

    public ThrottleMiddleware(RequestDelegate next, ILogger<ThrottleMiddleware> logger, ThrottleRule? rule = null)
    {
        _next = next; _logger = logger;
        _rule = rule ?? new ThrottleRule();
        _globalSemaphore = new SemaphoreSlim(_rule.MaxConcurrentRequests, _rule.MaxConcurrentRequests);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_rule.IsEnabled) { await _next(context); return; }

        if (!await _globalSemaphore.WaitAsync(_rule.QueueTimeout))
        {
            await HandleThrottled(context);
            return;
        }

        try { await _next(context); }
        finally { _globalSemaphore.Release(); }
    }

    private async Task HandleThrottled(HttpContext ctx)
    {
        _logger.LogWarning("Request throttled - system busy");

        if (ctx.Items["EdgeAuditRecord"] is EdgeAuditRecord audit)
            ctx.Items["EdgeAuditRecord"] = audit with { IsAllowed = false, DenialReason = "Throttled", Level = EdgeAuditLevel.Warning };

        ctx.Response.StatusCode = 503;
        ctx.Response.Headers.RetryAfter = "30";
        await ctx.Response.WriteAsJsonAsync(new { error = "service_busy", message = "Too many concurrent requests", retry_after = 30 });
    }
}

public static class ThrottleMiddlewareExtensions
{
    public static IApplicationBuilder UseThrottling(this IApplicationBuilder app) => app.UseMiddleware<ThrottleMiddleware>();
}
