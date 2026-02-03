using System.Collections.Concurrent;
using MaskAL.Domain.News.Application.NewsIngestion;
using MaskAL.Domain.News.Application.SentimentAnalysis;
using MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.NLPProcessing.Services;
using MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.Services;
using MaskAL.Domain.News.Infrastructure.NLPAdapters;
using MaskAL.Domain.News.Infrastructure.NewsProviders;
using MaskAL.Domain.Market.Infrastructure.MarketDataProviders;
using MaskAL.Domain.Market.Application.PriceIngestion;
using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Altyapı ve Veri Deposu (In-Memory Log) ---
// Canlı verileri tarayıcıya basmak için thread-safe bir kuyruk kullanıyoruz.
var liveIntelligenceQueue = new ConcurrentQueue<string>();

builder.Services.AddHttpClient<INlpEngine, OpenAiNlpAdapter>(client => {
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {builder.Configuration["OpenAi:ApiKey"]}");
});

builder.Services.AddHttpClient<INewsFetcher, BloombergProvider>();
builder.Services.AddSingleton<IMarketDataProvider, BinanceDataProvider>();

// --- 2. Uygulama İş Akışları (Use Cases) ---
builder.Services.AddScoped<NewsIngestionUseCase>();
builder.Services.AddScoped<SentimentAnalysisUseCase>();
builder.Services.AddScoped<IngestPriceTickUseCase>();

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// --- 3. Motorları Başlat (Background Engines) ---
// A. Fiyat Motoru
_ = Task.Run(async () => {
    using var scope = app.Services.CreateScope();
    var provider = scope.ServiceProvider.GetRequiredService<IMarketDataProvider>();
    var priceUseCase = scope.ServiceProvider.GetRequiredService<IngestPriceTickUseCase>();

    var symbols = new[] { "BTCUSDT", "ETHUSDT" };

    await foreach (var priceValue in provider.GetLivePriceStreamAsync(symbols, CancellationToken.None))
    {
        var log = $"[{DateTime.Now:HH:mm:ss}] 💰 MARKET: BTCUSDT -> {priceValue:C}";
        AddToDashboard(log, liveIntelligenceQueue);

        // 1. Nesneyi süslü parantez ile oluşturuyoruz (Çünkü AssetPrice.cs'de constructor yok)
        var assetPrice = new AssetPrice
        {
            Symbol = "BTCUSDT",
            Price = priceValue,
            Volume = 100.5m,
            Exchange = "Binance"
        };

        // 2. UseCase'i çağırıyoruz. 
        // UseCase artık AssetPrice beklediği için hata vermeyecek.
        await priceUseCase.ExecuteAsync(assetPrice);
    }
});

// B. Haber Motoru
_ = Task.Run(async () => {
    while (true)
    {
        using var scope = app.Services.CreateScope();
        var newsFetcher = scope.ServiceProvider.GetRequiredService<INewsFetcher>();

        var log = $"[{DateTime.Now:HH:mm:ss}] 📰 NEWS: Bloomberg taranıyor... Yeni sinyaller bekleniyor.";
        AddToDashboard(log, liveIntelligenceQueue);

        // 5 dakikada bir kontrol et
        await Task.Delay(TimeSpan.FromMinutes(5));
    }
});

// --- 4. Görselleştirme ve Endpoint'ler ---

app.MapGet("/", () => Results.Content(@$"
    <html>
        <body style='background:#111; color:#eee; font-family:sans-serif; text-align:center; padding-top:100px;'>
            <h1>🛡️ MaskAL Intelligence Layer is ACTIVE</h1>
            <p>Sistem arka planda veri topluyor ve analiz ediyor.</p>
            <a href='/dashboard' style='color:#0f0; font-weight:bold; text-decoration:none; border:1px solid #0f0; padding:10px;'>CANLI PANELİ AÇ</a>
        </body>
    </html>", "text/html"));

app.MapGet("/dashboard", () => {
    var html = @"
    <html>
        <head>
            <title>MaskAL | Live Intelligence</title>
            <meta http-equiv='refresh' content='2'>
            <style>
                body { background: #0a0a0a; color: #00ff41; font-family: 'Courier New', monospace; padding: 20px; }
                .log-entry { margin-bottom: 5px; border-left: 3px solid #008f11; padding-left: 10px; animation: fadeIn 0.5s; }
                @keyframes fadeIn { from { opacity: 0; } to { opacity: 1; } }
                h2 { color: #fff; text-shadow: 0 0 10px #00ff41; }
                .status { color: #fff; background: #008f11; padding: 5px; font-size: 0.8em; }
            </style>
        </head>
        <body>
            <h2>🚀 MaskAL Live Intelligence Feed <span class='status'>LIVE</span></h2>
            <hr border='0' height='1' style='background:#333'>
            <div id='logs'>";

    foreach (var entry in liveIntelligenceQueue.Reverse())
    {
        html += $"<div class='log-entry'>{entry}</div>";
    }

    html += "</div></body></html>";
    return Results.Content(html, "text/html");
});

app.Run();

// Yardımcı Metot: Dashboard'u temiz tutmak için
void AddToDashboard(string message, ConcurrentQueue<string> queue)
{
    queue.Enqueue(message);
    if (queue.Count > 30) queue.TryDequeue(out _); // Sadece son 30 hareketi göster
}


//porthttps://localhost:7033/