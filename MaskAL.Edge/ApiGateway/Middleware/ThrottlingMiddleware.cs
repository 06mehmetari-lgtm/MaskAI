using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MaskAL.Edge.ApiGateway.Middleware;

public class ThrottlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ThrottlingMiddleware> _logger;
    
    // Config: Max concurrent requests globally (Portfolio/Scanner polling + normal traffic)
    private static int _concurrentRequests = 0;
    private const int MaxConcurrentRequests = 120;

    public ThrottlingMiddleware(RequestDelegate next, ILogger<ThrottlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (Interlocked.Increment(ref _concurrentRequests) > MaxConcurrentRequests)
        {
            Interlocked.Decrement(ref _concurrentRequests);
            _logger.LogWarning("System overloaded. Throttling request.");
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsync("Server is busy. Please try again.");
            return;
        }

        try
        {
            await _next(context);
        }
        finally
        {
            Interlocked.Decrement(ref _concurrentRequests);
        }
    }
}
