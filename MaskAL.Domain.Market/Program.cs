using MaskAL.Domain.Market.Application.Analytics;
using MaskAL.Domain.Market.Application.OrderBook;
using MaskAL.Domain.Market.Application.PriceIngestion;
using MaskAL.Domain.Market.Domain.MarketAnomaly.Services;
using MaskAL.Domain.Market.Domain.VolatilityEngine.Services;
using MaskAL.Domain.Market.Infrastructure.MarketDataProviders;
using MaskAL.Domain.Market.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Domain Servislerini Kaydet ---
builder.Services.AddSingleton<VolatilityCalculationService>();
builder.Services.AddSingleton<MarketAnomalyDetector>();

// --- 2. Infrastructure (Altyapı) Servislerini Kaydet ---
builder.Services.AddSingleton<IMarketDataProvider, BinanceDataProvider>();
builder.Services.AddSingleton<MarketEventBus>();

// --- 3. Application Use Case'lerini Kaydet ---
builder.Services.AddScoped<IngestPriceTickUseCase>();
builder.Services.AddScoped<UpdateOrderBookUseCase>();
builder.Services.AddScoped<RunMarketAnalyticsUseCase>();

var app = builder.Build();

// --- 4. Sistemi Çalıştır (Arka Planda Veri Çekmeye Başla) ---
// Not: Gerçek projede bu bir 'BackgroundService' (Worker) içinde olmalıdır.
var ingestor = app.Services.GetRequiredService<IMarketDataProvider>();
var symbols = new[] { "BTCUSDT", "ETHUSDT" };
var ct = new CancellationTokenSource().Token;

// Arka planda Binance'e bağlan ve verileri ekrana bas
_ = Task.Run(async () =>
{
    await foreach (var price in ingestor.GetLivePriceStreamAsync(symbols, ct))
    {
        Console.WriteLine($"[CANLI] {price.Symbol}: {price.Price} | Vol: {price.Volume}");
        // Burada IngestPriceTickUseCase çağrılarak analiz süreci başlatılabilir.
    }
});

app.MapGet("/", () => "MaskAL Market Intelligence is Running...");
app.Run();