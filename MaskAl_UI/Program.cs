using MaskAL.CloudPlatform;
using MaskAL.Edge;
using Microsoft.AspNetCore.Authentication;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    var policy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                     .RequireAuthenticatedUser()
                     .Build();
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(policy));
});
    builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5); // 5 minute inactivity timeout
        options.SlidingExpiration = true; // Reset timer on activity
        
        // Single Session Enforcement
        options.Events.OnValidatePrincipal = async context =>
        {
            var userPrincipal = context.Principal;
            var sessionClaim = userPrincipal?.FindFirst("SessionId");
            
            // If user is logged in (has SessionId) but it doesn't match the current "valid" session ID
            if (sessionClaim != null && sessionClaim.Value != MaskAl_UI.Services.UserSessionManager.AdminCurrentSessionId)
            {
                // This means a newer login has occurred elsewhere
                context.RejectPrincipal(); // Invalidate this session
                await context.HttpContext.SignOutAsync("Cookies");
            }
        };
    });
// Market
builder.Services.AddSingleton<MaskAL.Domain.Market.Infrastructure.MarketDataProviders.IMarketDataProvider, MaskAL.Domain.Market.Infrastructure.MarketDataProviders.BinanceDataProvider>();

// News
builder.Services.AddHttpClient();
builder.Services.AddSingleton<MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.Services.INewsFetcher, MaskAL.Domain.News.Infrastructure.NewsProviders.BloombergProvider>();
builder.Services.AddSingleton<MaskAL.Domain.News.Application.Services.NewsService>();

// DataPlatform
builder.Services.AddSingleton<MaskAL.DataPlatform.Services.DataService>();

// Trading
builder.Services.AddSingleton<MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters.IExchangeAdapter, MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters.MockExchangeAdapter>();
builder.Services.AddSingleton<MaskAL.Domain.Trading.Domain.RiskChecks.Policies.IRiskPolicy, MaskAL.Domain.Trading.Domain.RiskChecks.Policies.MaxOrderSizePolicy>();
builder.Services.AddSingleton<MaskAL.Domain.Trading.Domain.RiskChecks.Policies.IRiskPolicy, MaskAL.Domain.Trading.Domain.RiskChecks.Policies.BalancePolicy>();
builder.Services.AddScoped<MaskAL.Domain.Trading.Application.PlaceOrder.PlaceOrderUseCase>();

// CloudPlatform
builder.Services.AddCloudPlatform(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Server=.;Database=MaskAL_Cloud;Trusted_Connection=True;TrustServerCertificate=True;");

// AI Platform
builder.Services.AddSingleton<MaskAL.AI.Platform.SentimentAnalysis.MarketSentimentAnalyzer>();

// Borsa Platform - Robust Multi-Provider Strategy
builder.Services.AddHttpClient<MaskAL.Domain.Borsa.Infrastructure.DataProviders.BigparaBorsaProvider>();
builder.Services.AddHttpClient<MaskAL.Domain.Borsa.Infrastructure.DataProviders.YahooFinanceBorsaProvider>();

// Register Composite Provider as the primary IBorsaDataProvider
builder.Services.AddScoped<MaskAL.Domain.Borsa.Application.Services.IBorsaDataProvider>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<MaskAL.Domain.Borsa.Infrastructure.DataProviders.CompositeBorsaProvider>>();
    var bigpara = sp.GetRequiredService<MaskAL.Domain.Borsa.Infrastructure.DataProviders.BigparaBorsaProvider>();
    var yahoo = sp.GetRequiredService<MaskAL.Domain.Borsa.Infrastructure.DataProviders.YahooFinanceBorsaProvider>();
    
    // Priority: Bigpara (Fast/Reliable) -> Yahoo (Comprehensive/Backup)
    return new MaskAL.Domain.Borsa.Infrastructure.DataProviders.CompositeBorsaProvider(new MaskAL.Domain.Borsa.Application.Services.IBorsaDataProvider[] { bigpara, yahoo }, logger);
});

// Trading Bot - Binance API Client
builder.Services.AddHttpClient<MaskAL.Domain.TradingBot.Interfaces.IBinanceRestClient, MaskAL.Domain.TradingBot.Services.BinanceRestClient>();

// Trading Bot - Scanner Services
builder.Services.AddSingleton<MaskAl_UI.Services.MarketCache>();
builder.Services.AddScoped<MaskAL.Domain.TradingBot.Analysis.CoinAnalyzer>();
builder.Services.AddScoped<MaskAL.Domain.TradingBot.Analysis.MarketScanner>();
builder.Services.AddHostedService<MaskAl_UI.Services.CryptoAIService>();
// FAZ 7 (rapor B.3, C.7): Arka planda periyodik kademe dolumu + SL/TP/trailing; GetPortfolio'dan bağımsız
builder.Services.AddHostedService<MaskAl_UI.Services.TradingBackgroundService>();

// Trading Bot - Paper Trading Services
builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.WalletService>();
builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.PositionService>();
builder.Services.AddSingleton<MaskAL.Domain.TradingBot.Services.TradeHistoryService>();
builder.Services.AddScoped<MaskAL.Domain.TradingBot.Services.OrderExecutor>();

// TradingBot sabitleri — appsettings "TradingBot" bölümü (Faz 2, rapor B.1)
builder.Services.AddOptions<MaskAl_UI.Options.TradingBotOptions>()
    .Bind(builder.Configuration.GetSection(MaskAl_UI.Options.TradingBotOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<MaskAl_UI.Options.TradingBotOptions>, MaskAl_UI.Options.TradingBotOptionsValidator>();

builder.Services.AddHostedService<MaskAL.Domain.Borsa.Infrastructure.Hubs.BorsaUpdateService>();

var app = builder.Build();

// TradingBot options doğrulamasını uygulama başında tetikle (hatalı config ile başlamayı engelle)
_ = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<MaskAl_UI.Options.TradingBotOptions>>().Value;

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// 1. Authenticate (Cookie -> User)
app.UseAuthentication();

// 2. Edge / Gateway Layer (Enforces Auth & Perms) - MUST be after UseAuthentication
app.UseEdgeMiddleware();

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<MaskAL.CloudPlatform.Infrastructure.Messaging.SystemStatusHub>("/systemStatus");
app.MapHub<MaskAL.Domain.Borsa.Infrastructure.Hubs.BorsaHub>("/borsaHub");
app.MapHub<MaskAL.CloudPlatform.Infrastructure.Messaging.TradingHub>("/tradingHub");

app.Run();
