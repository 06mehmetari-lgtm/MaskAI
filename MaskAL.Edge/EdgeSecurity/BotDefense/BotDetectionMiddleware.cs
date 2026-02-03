using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MaskAL.Edge.AuditEdge;

namespace MaskAL.Edge.EdgeSecurity.BotDefense;

/// <summary>
/// Bot tespit ve engelleme middleware.
/// </summary>
public sealed class BotDetectionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<BotDetectionMiddleware> _logger;
    private readonly List<BotSignature> _signatures;

    public BotDetectionMiddleware(RequestDelegate next, ILogger<BotDetectionMiddleware> logger, IEnumerable<BotSignature>? signatures = null)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _signatures = (signatures ?? BotSignaturePresets.GetDefaultSignatures()).ToList();
        foreach (var sig in _signatures) sig.CompilePattern();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var userAgent = context.Request.Headers.UserAgent.FirstOrDefault();
        var result = DetectBot(userAgent, context);

        if (result.ShouldBlock)
        {
            await HandleBlockedBot(context, result);
            return;
        }

        if (result.IsBot) context.Items["EdgeBotInfo"] = result;
        await _next(context);
    }

    private BotDetectionResult DetectBot(string? userAgent, HttpContext context)
    {
        if (string.IsNullOrEmpty(userAgent))
            return BotDetectionResult.Suspicious(70, "Empty User-Agent");

        foreach (var sig in _signatures)
        {
            if (sig.MatchesUserAgent(userAgent))
                return sig.ShouldBlock ? BotDetectionResult.BadBot(sig) : BotDetectionResult.GoodBot(sig);
        }

        int suspiciousScore = 0;
        if (!context.Request.Headers.ContainsKey("Accept-Language")) suspiciousScore += 20;
        if (!context.Request.Headers.ContainsKey("Accept-Encoding")) suspiciousScore += 15;
        if (userAgent.Length < 20) suspiciousScore += 25;

        return suspiciousScore >= 50 ? BotDetectionResult.Suspicious(suspiciousScore, "Suspicious headers") : BotDetectionResult.Human();
    }

    private async Task HandleBlockedBot(HttpContext context, BotDetectionResult result)
    {
        _logger.LogWarning("Bot blocked: {Reason}, UA: {UA}", result.Reason, context.Request.Headers.UserAgent.FirstOrDefault());

        if (context.Items["EdgeAuditRecord"] is EdgeAuditRecord auditRecord)
        {
            context.Items["EdgeAuditRecord"] = auditRecord with
            {
                IsAllowed = false,
                DenialReason = $"Bot: {result.Reason}",
                Level = EdgeAuditLevel.Security,
                SourceMiddleware = nameof(BotDetectionMiddleware)
            };
        }

        context.Response.StatusCode = 403;
        await context.Response.WriteAsJsonAsync(new { error = "forbidden", message = "Access denied" });
    }
}

public static class BotDetectionMiddlewareExtensions
{
    public static IApplicationBuilder UseBotDetection(this IApplicationBuilder app) => app.UseMiddleware<BotDetectionMiddleware>();
}
