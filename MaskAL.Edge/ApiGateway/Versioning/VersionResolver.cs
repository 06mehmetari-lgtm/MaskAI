using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MaskAL.Edge.ApiGateway.Versioning;

/// <summary>
/// Version resolver - URL veya header'dan API version çözümler.
/// </summary>
public sealed class VersionResolver
{
    private readonly ILogger<VersionResolver> _logger;
    private readonly Dictionary<string, ApiVersion> _versions;
    private static readonly Regex UrlVersionPattern = new(@"/api/v(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public VersionResolver(ILogger<VersionResolver> logger, IEnumerable<ApiVersion>? versions = null)
    {
        _logger = logger;
        _versions = (versions ?? GetDefaultVersions()).ToDictionary(v => v.Version, StringComparer.OrdinalIgnoreCase);
    }

    public VersionResolveResult Resolve(HttpContext context)
    {
        // 1. URL'den version al: /api/v1/...
        var path = context.Request.Path.Value ?? "";
        var urlMatch = UrlVersionPattern.Match(path);
        if (urlMatch.Success)
        {
            var ver = $"v{urlMatch.Groups[1].Value}";
            return CreateResult(ver, context);
        }

        // 2. Header'dan version al
        var headerVer = context.Request.Headers["X-Api-Version"].FirstOrDefault()
                     ?? context.Request.Headers["Api-Version"].FirstOrDefault();
        if (!string.IsNullOrEmpty(headerVer))
            return CreateResult(headerVer, context);

        // 3. Accept header'dan: application/vnd.api.v1+json
        var accept = context.Request.Headers.Accept.FirstOrDefault();
        if (accept?.Contains("vnd.api.") == true)
        {
            var match = Regex.Match(accept, @"vnd\.api\.(v\d+)");
            if (match.Success) return CreateResult(match.Groups[1].Value, context);
        }

        // Default version
        return CreateResult("v1", context);
    }

    private VersionResolveResult CreateResult(string version, HttpContext context)
    {
        if (!_versions.TryGetValue(version, out var apiVersion))
            return VersionResolveResult.NotFound(version);

        if (apiVersion.IsSunset)
            return VersionResolveResult.Sunset(apiVersion);

        if (apiVersion.IsDeprecated)
        {
            context.Response.Headers["Deprecation"] = apiVersion.DeprecationDate?.ToString("o");
            if (apiVersion.SunsetDate.HasValue)
                context.Response.Headers["Sunset"] = apiVersion.SunsetDate.Value.ToString("o");
        }

        return VersionResolveResult.Found(apiVersion);
    }

    private static IEnumerable<ApiVersion> GetDefaultVersions()
    {
        yield return new ApiVersion { Version = "v1" };
        yield return new ApiVersion { Version = "v2", MinSupportedVersion = "v1" };
    }
}

public sealed class VersionResolveResult
{
    public bool IsFound { get; init; }
    public ApiVersion? Version { get; init; }
    public bool IsSunset { get; init; }
    public string? RequestedVersion { get; init; }

    public static VersionResolveResult Found(ApiVersion v) => new() { IsFound = true, Version = v };
    public static VersionResolveResult NotFound(string v) => new() { IsFound = false, RequestedVersion = v };
    public static VersionResolveResult Sunset(ApiVersion v) => new() { IsFound = true, Version = v, IsSunset = true };
}
