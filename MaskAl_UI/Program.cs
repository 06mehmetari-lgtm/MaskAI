using MaskAL.CloudPlatform;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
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





var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<MaskAL.CloudPlatform.Infrastructure.Messaging.SystemStatusHub>("/systemStatus");

app.Run();
