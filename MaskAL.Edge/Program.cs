using MaskAL.Edge;
using MaskAL.Edge.AuditEdge;
using MaskAL.Edge.ApiGateway.RateLimiting;
using MaskAL.Edge.ApiGateway.Throttling;
using MaskAL.Edge.EdgeSecurity.BotDefense;
using MaskAL.Edge.EdgeSecurity.DDoSProtection;
using MaskAL.Edge.EdgeSecurity.WAF;
using MaskAL.Edge.IdentityProxy.TokenValidation;

var builder = WebApplication.CreateBuilder(args);

// Edge services
builder.Services.AddEdgeServices(options =>
{
    options.TokenIssuer = "MaskAL";
    options.TokenAudience = "MaskAL.API";
    // Production'da config'den al
    options.TokenSigningKey = builder.Configuration["Jwt:Key"] ?? "MaskAL_Edge_SecretKey_Min32Chars!!";
});

var app = builder.Build();

// ════════════════════════════════════════════════════════════════
// MIDDLEWARE PIPELINE - SIRALAMA KRİTİK!
// ════════════════════════════════════════════════════════════════
// 1. Audit (İLK - tüm trafiği loglar)
app.UseEdgeAudit();

// 2. DDoS Protection (Erken engelleme)
app.UseDdosProtection();

// 3. Bot Defense
app.UseBotDetection();

// 4. WAF - SQL injection, XSS, prompt injection
app.UseWaf();

// 5. Rate Limiting
app.UseRateLimiting();

// 6. Throttling
app.UseThrottling();

// 7. Token Validation
app.UseTokenValidation();

// ════════════════════════════════════════════════════════════════
// ENDPOINTS
// ════════════════════════════════════════════════════════════════
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "MaskAL.Edge", timestamp = DateTime.UtcNow }));

app.MapGet("/", () => Results.Ok(new { service = "MaskAL.Edge", version = "1.0.0", description = "Zero Trust Entry Layer" }));

app.Run();
