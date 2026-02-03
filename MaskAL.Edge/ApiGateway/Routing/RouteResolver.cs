using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace MaskAL.Edge.ApiGateway.Routing;

/// <summary>
/// Request path'i route'lara eşler.
/// </summary>
public sealed class RouteResolver
{
    private readonly ILogger<RouteResolver> _logger;
    private readonly List<(RouteDefinition Route, Regex? Pattern)> _routes;
    private readonly IRoutePolicy _policy;

    public RouteResolver(ILogger<RouteResolver> logger, IEnumerable<RouteDefinition>? routes = null, IRoutePolicy? policy = null)
    {
        _logger = logger;
        _policy = policy ?? new DefaultRoutePolicy();
        _routes = (routes ?? GetDefaultRoutes())
            .OrderByDescending(r => r.Priority)
            .Select(r => (r, CompilePattern(r.Pattern)))
            .ToList();
    }

    public RouteResolveResult Resolve(string path, string method, RouteContext context)
    {
        foreach (var (route, pattern) in _routes)
        {
            if (!route.IsEnabled) continue;
            if (pattern != null && !pattern.IsMatch(path)) continue;
            if (route.Pattern == path || (pattern != null && pattern.IsMatch(path)))
            {
                var accessResult = _policy.Evaluate(route, context with { HttpMethod = method });
                if (!accessResult.IsAllowed)
                    return RouteResolveResult.Denied(route, accessResult.DenialReason);
                return RouteResolveResult.Found(route);
            }
        }
        return RouteResolveResult.NotFound(path);
    }

    private static Regex? CompilePattern(string pattern)
    {
        if (string.IsNullOrEmpty(pattern) || !pattern.Contains("{")) return null;
        var regexPattern = "^" + Regex.Escape(pattern).Replace(@"\{[^}]+\}", "[^/]+") + "$";
        return new Regex(regexPattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
    }

    private static IEnumerable<RouteDefinition> GetDefaultRoutes()
    {
        yield return new RouteDefinition { RouteId = "health", Pattern = "/health", TargetService = "internal", IsPublic = true };
        yield return new RouteDefinition { RouteId = "api-public", Pattern = "/api/public/{any}", TargetService = "api", IsPublic = true };
        yield return new RouteDefinition { RouteId = "api-v1", Pattern = "/api/v1/{any}", TargetService = "api", IsPublic = false };
    }
}

public sealed class RouteResolveResult
{
    public bool IsFound { get; init; }
    public RouteDefinition? Route { get; init; }
    public bool IsDenied { get; init; }
    public string? DenialReason { get; init; }
    public string? NotFoundPath { get; init; }

    public static RouteResolveResult Found(RouteDefinition route) => new() { IsFound = true, Route = route };
    public static RouteResolveResult NotFound(string path) => new() { IsFound = false, NotFoundPath = path };
    public static RouteResolveResult Denied(RouteDefinition route, string? reason) => new() { IsFound = true, Route = route, IsDenied = true, DenialReason = reason };
}
