using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MaskAL.Edge.ApiGateway.Middleware;

public class AuthEnforcementMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthEnforcementMiddleware> _logger;

    public AuthEnforcementMiddleware(RequestDelegate next, ILogger<AuthEnforcementMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";

        // 1. Whitelist: Always allow Login, Static Files, and SignalR Hubs (if needed for connection establishment)
        if (path.StartsWith("/account/login") || 
            path.StartsWith("/css") || 
            path.StartsWith("/js") || 
            path.StartsWith("/lib") ||
            path.StartsWith("/favicon.ico") ||
            path.StartsWith("/tradinghub") ||
            path.StartsWith("/borsahub") ||
            path.StartsWith("/systemstatus"))
        {
            await _next(context);
            return;
        }

        // 2. Gateway Check: User MUST be authenticated
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            _logger.LogWarning($"[Edge Security] Unauthorized access attempt to {path} from {context.Connection.RemoteIpAddress}");
            
            // Force Redirect to Login (Layer 2 Enforcement)
            context.Response.Redirect("/Account/Login");
            return;
        }

        // 3. Proceed to application
        await _next(context);
    }
}
