using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MaskAL.Edge.AuditEdge;

namespace MaskAL.Edge.EdgeSecurity.WAF;

/// <summary>
/// Web Application Firewall Middleware.
/// 
/// AMACI: SQL Injection, XSS, Prompt Injection gibi saldırıları
/// Edge seviyesinde engellemek. Bu middleware'de engellenen istek
/// asla Application katmanına ulaşmaz.
/// 
/// ÇALIŞMA PRENSİBİ:
/// 1. Request body, headers, query string, path'i tara
/// 2. Tanımlı kurallara göre kontrol et
/// 3. Eşleşme varsa ve IsBlocking=true ise 403 döndür
/// 4. Her durumda audit log yaz
/// </summary>
public sealed class WafMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<WafMiddleware> _logger;
    private readonly List<WafRule> _rules;

    public WafMiddleware(
        RequestDelegate next,
        ILogger<WafMiddleware> logger,
        IEnumerable<WafRule>? rules = null)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Kuralları yükle ve derle
        _rules = (rules ?? WafRulePresets.GetDefaultRules())
            .Where(r => r.IsEnabled)
            .ToList();

        foreach (var rule in _rules)
        {
            rule.CompilePattern();
        }

        _logger.LogInformation("WAF initialized with {RuleCount} rules", _rules.Count);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Request'i analiz et
        var analysisResult = await AnalyzeRequestAsync(context);

        if (analysisResult.HasViolations)
        {
            var blockingViolation = analysisResult.Violations.FirstOrDefault(v => v.Rule.IsBlocking);

            if (blockingViolation != null)
            {
                await HandleBlockedRequest(context, blockingViolation);
                return;
            }

            // Non-blocking violations - sadece logla
            foreach (var violation in analysisResult.Violations)
            {
                _logger.LogWarning(
                    "WAF Rule {RuleId} triggered (non-blocking): {Description}. " +
                    "Matched: {MatchedContent} in {Target}",
                    violation.Rule.RuleId,
                    violation.Rule.Description,
                    violation.MatchResult.MatchedContent,
                    violation.Target);
            }
        }

        await _next(context);
    }

    private async Task<WafAnalysisResult> AnalyzeRequestAsync(HttpContext context)
    {
        var violations = new List<WafViolation>();

        // 1. Path analizi
        if (!string.IsNullOrEmpty(context.Request.Path.Value))
        {
            CheckContent(context.Request.Path.Value, WafRuleTarget.Path, violations);
        }

        // 2. Query string analizi
        foreach (var (key, values) in context.Request.Query)
        {
            CheckContent(key, WafRuleTarget.QueryString, violations);
            foreach (var value in values)
            {
                if (!string.IsNullOrEmpty(value))
                {
                    CheckContent(value, WafRuleTarget.QueryString, violations);
                }
            }
        }

        // 3. Headers analizi (güvenli header'ları atla)
        var skipHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Authorization", "Cookie", "Host", "User-Agent", "Accept",
            "Accept-Language", "Accept-Encoding", "Connection", "Cache-Control"
        };

        foreach (var (key, values) in context.Request.Headers)
        {
            if (skipHeaders.Contains(key)) continue;

            foreach (var value in values)
            {
                if (!string.IsNullOrEmpty(value))
                {
                    CheckContent(value, WafRuleTarget.Headers, violations);
                }
            }
        }

        // 4. Body analizi (POST, PUT, PATCH için)
        if (HasRequestBody(context.Request))
        {
            var body = await ReadRequestBodyAsync(context.Request);
            if (!string.IsNullOrEmpty(body))
            {
                CheckContent(body, WafRuleTarget.Body, violations);
            }
        }

        return new WafAnalysisResult { Violations = violations };
    }

    private void CheckContent(string content, WafRuleTarget target, List<WafViolation> violations)
    {
        foreach (var rule in _rules)
        {
            // Bu kural bu hedefe uygulanacak mı?
            if (!rule.Target.HasFlag(target) && rule.Target != WafRuleTarget.All)
            {
                continue;
            }

            var matchResult = rule.Match(content);
            if (matchResult.IsMatched)
            {
                violations.Add(new WafViolation
                {
                    Rule = rule,
                    MatchResult = matchResult,
                    Target = target
                });

                // Blocking rule bulundu, erken çık (performans)
                if (rule.IsBlocking)
                {
                    return;
                }
            }
        }
    }

    private static bool HasRequestBody(HttpRequest request)
    {
        return request.ContentLength > 0 ||
               request.Headers.TransferEncoding.Any(e => e?.Contains("chunked") == true);
    }

    private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
    {
        // Body'yi tekrar okunabilir yap
        request.EnableBuffering();

        var body = string.Empty;

        try
        {
            // Max 1MB oku (DoS koruması)
            const int maxLength = 1024 * 1024;
            var buffer = new byte[Math.Min(request.ContentLength ?? maxLength, maxLength)];
            var bytesRead = await request.Body.ReadAsync(buffer);

            if (bytesRead > 0)
            {
                body = Encoding.UTF8.GetString(buffer, 0, bytesRead);
            }
        }
        finally
        {
            // Body position'ı sıfırla
            request.Body.Position = 0;
        }

        return body;
    }

    private async Task HandleBlockedRequest(HttpContext context, WafViolation violation)
    {
        _logger.LogWarning(
            "WAF BLOCKED request: Rule {RuleId} ({Category}), " +
            "Severity: {Severity}, Path: {Path}, IP: {IP}",
            violation.Rule.RuleId,
            violation.Rule.Category,
            violation.Rule.Severity,
            context.Request.Path,
            context.Connection.RemoteIpAddress);

        // Audit kaydını güncelle
        if (context.Items["EdgeAuditRecord"] is EdgeAuditRecord auditRecord)
        {
            context.Items["EdgeAuditRecord"] = auditRecord with
            {
                IsAllowed = false,
                DenialReason = $"WAF: {violation.Rule.RuleId}",
                Level = violation.Rule.Severity >= 8
                    ? EdgeAuditLevel.Critical
                    : EdgeAuditLevel.Security,
                SourceMiddleware = nameof(WafMiddleware),
                Metadata = new Dictionary<string, string>
                {
                    ["WafRuleId"] = violation.Rule.RuleId,
                    ["WafCategory"] = violation.Rule.Category.ToString(),
                    ["WafSeverity"] = violation.Rule.Severity.ToString(),
                    ["MatchedContent"] = violation.MatchResult.MatchedContent ?? "N/A"
                }
            };
        }

        context.Response.StatusCode = 403;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "forbidden",
            message = "Request blocked by security policy",
            reference = context.Items["EdgeRequestId"]?.ToString()
        });
    }
}

/// <summary>
/// WAF analiz sonucu
/// </summary>
public sealed class WafAnalysisResult
{
    public List<WafViolation> Violations { get; init; } = new();
    public bool HasViolations => Violations.Count > 0;
}

/// <summary>
/// WAF ihlali
/// </summary>
public sealed class WafViolation
{
    public required WafRule Rule { get; init; }
    public required WafMatchResult MatchResult { get; init; }
    public WafRuleTarget Target { get; init; }
}

/// <summary>
/// WAF middleware extension
/// </summary>
public static class WafMiddlewareExtensions
{
    public static IApplicationBuilder UseWaf(this IApplicationBuilder app)
    {
        return app.UseMiddleware<WafMiddleware>();
    }
}
