var builder = WebApplication.CreateBuilder(args);

// Sistemin sağlık durumunu kontrol eden servisi ekle
builder.Services.AddHealthChecks();

var app = builder.Build();

// 1. Kubernetes'in "Yaşıyor musun?" diye soracağı adres
app.MapHealthChecks("/health");

// 2. Biz tarayıcıdan girince göreceğimiz mesaj
app.MapGet("/", () => new
{
    Project = "MaskAL Enterprise Platform",
    Layer = "11 - Cloud & Resilience",
    Status = "Operational 🚀",
    Time = DateTime.UtcNow
});

app.Run();