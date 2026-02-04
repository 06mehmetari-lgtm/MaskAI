using MaskAL.Edge.ApiGateway.Middleware;
using Microsoft.AspNetCore.Builder;

namespace MaskAL.Edge;

public static class SecurityExtensions
{
    public static IApplicationBuilder UseEdgeMiddleware(this IApplicationBuilder app)
    {
        app.UseMiddleware<ThrottlingMiddleware>();
        app.UseMiddleware<RateLimitingMiddleware>();
        app.UseMiddleware<AuthEnforcementMiddleware>(); // Strict Auth Check
        return app;
    }
}
