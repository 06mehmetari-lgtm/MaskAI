using MaskAL.CloudPlatform;
using MaskAL.Edge;
using Microsoft.AspNetCore.Authentication;

// ─── Builder setup ─────────────────────────────────────────────────────────
var builder = WebApplication.CreateBuilder(args);

// ─── Options + Validation (TradingBot — fail-fast on invalid config) ───────
builder.Services.AddOptions<MaskAl_UI.Options.TradingBotOptions>()
    .Bind(builder.Configuration.GetSection(MaskAl_UI.Options.TradingBotOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<MaskAl_UI.Options.TradingBotOptions>, MaskAl_UI.Options.TradingBotOptionsValidator>();

// ─── Services: MVC, Auth, Routing ───────────────────────────────────────────
builder.Services.AddControllersWithViews(options =>
{
    var policy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(policy));
    options.Filters.Add(new MaskAl_UI.Filters.ClientResetExceptionFilter());
});
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Cookie.Name = ".MaskAL.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Events.OnValidatePrincipal = async context =>
        {
            var userPrincipal = context.Principal;
            var sessionClaim = userPrincipal?.FindFirst("SessionId");
            var currentId = MaskAl_UI.Services.UserSessionManager.AdminCurrentSessionId;
            if (sessionClaim == null) return;
            if (currentId == null)
            {
                context.ShouldRenew = true;
                MaskAl_UI.Services.UserSessionManager.AdminCurrentSessionId = sessionClaim.Value;
                return;
            }
            if (sessionClaim.Value != currentId)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync("Cookies");
            }
        };
    });

// ─── Services: Market ──────────────────────────────────────────────────────
builder.Services.AddSingleton<MaskAL.Domain.Market.Infrastructure.MarketDataProviders.IMarketDataProvider, MaskAL.Domain.Market.Infrastructure.MarketDataProviders.BinanceDataProvider>();

// ─── Services: News ────────────────────────────────────────────────────────
builder.Services.AddHttpClient();
builder.Services.AddSingleton<MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.Services.INewsFetcher, MaskAL.Domain.News.Infrastructure.NewsProviders.BloombergProvider>();
builder.Services.AddSingleton<MaskAL.Domain.News.Application.Services.NewsService>();

// ─── Services: DataPlatform ────────────────────────────────────────────────
builder.Services.AddSingleton<MaskAL.DataPlatform.Services.DataService>();

// ─── Services: Trading (Core) ───────────────────────────────────────────────
builder.Services.AddSingleton<MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters.IExchangeAdapter, MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters.MockExchangeAdapter>();
builder.Services.AddSingleton<MaskAL.Domain.Trading.Domain.RiskChecks.Policies.IRiskPolicy, MaskAL.Domain.Trading.Domain.RiskChecks.Policies.MaxOrderSizePolicy>();
builder.Services.AddSingleton<MaskAL.Domain.Trading.Domain.RiskChecks.Policies.IRiskPolicy, MaskAL.Domain.Trading.Domain.RiskChecks.Policies.BalancePolicy>();
builder.Services.AddScoped<MaskAL.Domain.Trading.Application.PlaceOrder.PlaceOrderUseCase>();

// ─── Services: CloudPlatform ───────────────────────────────────────────────
builder.Services.AddCloudPlatform(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Server=.;Database=MaskAL_Cloud;Trusted_Connection=True;TrustServerCertificate=True;");

// ─── Services: AI Platform ──────────────────────────────────────────────────
builder.Services.AddSingleton<MaskAL.AI.Platform.SentimentAnalysis.MarketSentimentAnalyzer>();

// ─── Services: Borsa (Multi-Provider) ───────────────────────────────────────
builder.Services.AddHttpClient<MaskAL.Domain.Borsa.Infrastructure.DataProviders.BigparaBorsaProvider>();
builder.Services.AddHttpClient<MaskAL.Domain.Borsa.Infrastructure.DataProviders.YahooFinanceBorsaProvider>();
builder.Services.AddScoped<MaskAL.Domain.Borsa.Application.Services.IBorsaDataProvider>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<MaskAL.Domain.Borsa.Infrastructure.DataProviders.CompositeBorsaProvider>>();
    var bigpara = sp.GetRequiredService<MaskAL.Domain.Borsa.Infrastructure.DataProviders.BigparaBorsaProvider>();
    var yahoo = sp.GetRequiredService<MaskAL.Domain.Borsa.Infrastructure.DataProviders.YahooFinanceBorsaProvider>();
    return new MaskAL.Domain.Borsa.Infrastructure.DataProviders.CompositeBorsaProvider(new MaskAL.Domain.Borsa.Application.Services.IBorsaDataProvider[] { bigpara, yahoo }, logger);
});
builder.Services.AddHostedService<MaskAL.Domain.Borsa.Infrastructure.Hubs.BorsaUpdateService>();

// ─── Services: TradingBot (Binance, Scanner, Hosted Engine, Paper Trading) ───
builder.Services.AddHttpClient<MaskAL.Domain.TradingBot.Services.BinanceRestClient>();
builder.Services.AddSingleton<MaskAl_UI.Services.TestCoinService>();
builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Interfaces.IBinanceRestClient>(sp =>
    new MaskAl_UI.Services.TestCoinAwareBinanceDecorator(sp.GetRequiredService<MaskAL.Domain.TradingBot.Services.BinanceRestClient>(), sp.GetRequiredService<MaskAl_UI.Services.TestCoinService>()));
builder.Services.AddHostedService<MaskAl_UI.Services.TestCoinSeederHostedService>();
builder.Services.AddSingleton<MaskAl_UI.Services.MarketCache>();
builder.Services.AddScoped<MaskAL.Domain.TradingBot.Analysis.CoinAnalyzer>();
builder.Services.AddScoped<MaskAL.Domain.TradingBot.Analysis.MarketScanner>();
builder.Services.AddScoped<MaskAL.Domain.TradingBot.Services.FastAlSatAnalysisService>();
builder.Services.AddHostedService<MaskAl_UI.Services.CryptoAIService>();
builder.Services.AddHostedService<MaskAl_UI.Services.TradingBackgroundService>();
builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.WalletService>();
            builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.PositionService>();
            builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.TradeHistoryService>();
            builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.TradingLogService>();
            builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.OrderExecutor>();

// ─── Build application ─────────────────────────────────────────────────────
var app = builder.Build();

// ─── Observability: Boot + Options validation (fail-fast already enforced) ───
try
{
    var opts = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<MaskAl_UI.Options.TradingBotOptions>>().Value;
    app.Logger.LogInformation("TradingBot engine boot: options validated. Enabled={Enabled}, Mode={Mode}, BackgroundUserId={BackgroundUserId}.",
        opts.Enabled, opts.Mode ?? "Classic", opts.BackgroundUserId ?? "demo_user");
    if (!opts.Enabled)
        app.Logger.LogWarning("TradingBot is disabled. Hosted services will not execute new trades until enabled in config.");
}
catch (Microsoft.Extensions.Options.OptionsValidationException ex)
{
    app.Logger.LogCritical(ex, "TradingBot options validation failed. Application cannot start.");
    throw;
}

// ─── Middleware pipeline ────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseEdgeMiddleware();
app.UseRouting();
app.UseAuthorization();

// ─── Routing + endpoints ───────────────────────────────────────────────────
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<MaskAL.CloudPlatform.Infrastructure.Messaging.SystemStatusHub>("/systemStatus");
app.MapHub<MaskAL.Domain.Borsa.Infrastructure.Hubs.BorsaHub>("/borsaHub");
app.MapHub<MaskAL.CloudPlatform.Infrastructure.Messaging.TradingHub>("/tradingHub");

app.Run();
