using MaskAL.DataPlatform.TimeSeriesDB.MarketTicks;

namespace MaskAL.DataPlatform.Services;

public class DataService
{
    // Gerçek senaryoda burası TimeSeriesDB'ye (InfluxDB, TimescaleDB, vb.) bağlanır.
    public Task<IEnumerable<PriceTick>> GetHistoricalTicksAsync(string symbol)
    {
        var ticks = new List<PriceTick>();
        var now = DateTime.UtcNow;
        var random = new Random();
        decimal basePrice = symbol == "BTCUSDT" ? 95000 : 3500;

        // Mock veri üretimi (Son 1 saatlik 50 veri)
        for (int i = 0; i < 50; i++)
        {
            ticks.Add(new PriceTick
            {
                Symbol = symbol,
                Price = (double)(basePrice + (decimal)(random.NextDouble() * 100 - 50)),
                Volume = random.NextDouble() * 2,
                Time = now.AddMinutes(-i)
                // Exchange propertysi yok
            });
        }

        return Task.FromResult(ticks.AsEnumerable());
    }
}
