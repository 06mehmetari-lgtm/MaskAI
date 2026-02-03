namespace MaskAL.Edge.ApiGateway.Routing;

/// <summary>
/// Route tanımı - isteğin hangi servise yönlendirileceğini belirler.
/// </summary>
public sealed class RouteDefinition
{
    public string RouteId { get; init; } = string.Empty;
    public string Pattern { get; init; } = string.Empty;
    public string TargetService { get; init; } = string.Empty;
    public bool IsPublic { get; init; }
    public IReadOnlyList<string> RequiredScopes { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AllowedMethods { get; init; } = ["GET", "POST", "PUT", "DELETE", "PATCH"];
    public string ApiVersion { get; init; } = "v1";
    public int Priority { get; init; } = 100;
    public TimeSpan? Timeout { get; init; }
    public bool IsEnabled { get; init; } = true;
    public RouteType Type { get; init; } = RouteType.Internal;
    public Dictionary<string, string>? Metadata { get; init; }
}

public enum RouteType
{
    Internal = 0, External = 1, Partner = 2, Admin = 3
}

public sealed record RouteContext
{
    public string ClientIp { get; init; } = string.Empty;
    public string? UserId { get; init; }
    public string? ClientId { get; init; }
    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();
    public bool IsAuthenticated { get; init; }
    public string HttpMethod { get; init; } = string.Empty;
}

public sealed class RouteAccessResult
{
    public bool IsAllowed { get; init; }
    public string? DenialReason { get; init; }
    public static RouteAccessResult Allow() => new() { IsAllowed = true };
    public static RouteAccessResult Deny(string reason) => new() { IsAllowed = false, DenialReason = reason };
}

public interface IRoutePolicy
{
    string PolicyName { get; }
    bool CanAccess(RouteDefinition route, RouteContext context);
    RouteAccessResult Evaluate(RouteDefinition route, RouteContext context);
}

public sealed class DefaultRoutePolicy : IRoutePolicy
{
    public string PolicyName => "Default";
    public bool CanAccess(RouteDefinition route, RouteContext context) => Evaluate(route, context).IsAllowed;

    public RouteAccessResult Evaluate(RouteDefinition route, RouteContext context)
    {
        if (!route.IsEnabled) return RouteAccessResult.Deny("Route disabled");
        if (!route.AllowedMethods.Contains(context.HttpMethod, StringComparer.OrdinalIgnoreCase))
            return RouteAccessResult.Deny($"Method {context.HttpMethod} not allowed");
        if (route.IsPublic) return RouteAccessResult.Allow();
        if (!context.IsAuthenticated) return RouteAccessResult.Deny("Authentication required");
        if (route.RequiredScopes.Count > 0 && !route.RequiredScopes.Any(s => context.Scopes.Contains(s)))
            return RouteAccessResult.Deny("Missing required scope");
        return RouteAccessResult.Allow();
    }
}
