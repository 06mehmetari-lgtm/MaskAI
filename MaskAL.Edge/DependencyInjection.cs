using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using MaskAL.Edge.AuditEdge;
using MaskAL.Edge.ApiGateway.RateLimiting;
using MaskAL.Edge.ApiGateway.Routing;
using MaskAL.Edge.ApiGateway.Throttling;
using MaskAL.Edge.ApiGateway.Versioning;
using MaskAL.Edge.EdgeSecurity.BotDefense;
using MaskAL.Edge.EdgeSecurity.DDoSProtection;
using MaskAL.Edge.EdgeSecurity.WAF;
using MaskAL.Edge.IdentityProxy.TokenValidation;

namespace MaskAL.Edge;

/// <summary>
/// Edge katmanı Dependency Injection yapılandırması.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Tüm Edge servislerini ekler.
    /// </summary>
    public static IServiceCollection AddEdgeServices(this IServiceCollection services, Action<EdgeOptions>? configure = null)
    {
        var options = new EdgeOptions();
        configure?.Invoke(options);

        // AuditEdge
        services.AddSingleton<IAuditSink, ConsoleAuditSink>();

        // IdentityProxy
        services.AddSingleton(new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.TokenIssuer,
            ValidateAudience = true,
            ValidAudience = options.TokenAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.TokenSigningKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        });
        services.AddSingleton<TokenValidator>();
        services.AddSingleton<IIdentityPolicy, DefaultIdentityPolicy>();
        services.AddSingleton<IIdentityPolicy, PublicEndpointPolicy>();

        // EdgeSecurity
        services.AddSingleton(options.DdosPolicy);
        services.AddSingleton<TrafficAnalyzer>();
        foreach (var sig in BotSignaturePresets.GetDefaultSignatures())
            services.AddSingleton(sig);
        foreach (var rule in WafRulePresets.GetDefaultRules())
            services.AddSingleton(rule);

        // ApiGateway
        services.AddSingleton<IRoutePolicy, DefaultRoutePolicy>();
        services.AddSingleton<RouteResolver>();
        services.AddSingleton<IRateLimitPolicy, DefaultRateLimitPolicy>();
        services.AddSingleton(options.ThrottleRule);
        services.AddSingleton<VersionResolver>();

        return services;
    }
}

/// <summary>
/// Edge yapılandırma seçenekleri.
/// </summary>
public sealed class EdgeOptions
{
    public string TokenIssuer { get; set; } = "MaskAL";
    public string TokenAudience { get; set; } = "MaskAL.API";
    public string TokenSigningKey { get; set; } = "MaskAL_Edge_SecretKey_Min32Chars!!";
    public DdosPolicy DdosPolicy { get; set; } = new();
    public ThrottleRule ThrottleRule { get; set; } = new();
}
