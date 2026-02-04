using MaskAL.Domain.Borsa.Application.Services;
using MaskAL.Domain.Borsa.Domain.Entities;
using MaskAL.Domain.Borsa.Domain.ValueObjects;
using Newtonsoft.Json.Linq;

namespace MaskAL.Domain.Borsa.Infrastructure.DataProviders;

public class YahooFinanceBorsaProvider : IBorsaDataProvider
{
    private readonly HttpClient _httpClient;
    
    // BIST 30 - En büyük 30 şirket (gerçek veriler Yahoo Finance'tan)
    private static readonly List<(string Sembol, string Ad, string Sektor)> BistHisseler = new()
    {
        ("THYAO", "Türk Hava Yolları", "Ulaştırma"),
        ("GARAN", "Garanti BBVA", "Bankacılık"),
        ("AKBNK", "Akbank", "Bankacılık"),
        ("ISCTR", "İş Bankası (C)", "Bankacılık"),
        ("YKBNK", "Yapı Kredi Bankası", "Bankacılık"),
        ("SAHOL", "Sabancı Holding", "Holding"),
        ("KCHOL", "Koç Holding", "Holding"),
        ("TUPRS", "Tüpraş", "Petrol"),
        ("EREGL", "Ereğli Demir Çelik", "Metal"),
        ("ASELS", "Aselsan", "Savunma"),
        ("BIMAS", "BİM", "Perakende"),
        ("SISE", "Şişe Cam", "Cam"),
        ("PETKM", "Petkim", "Kimya"),
        ("KRDMD", "Kardemir (D)", "Metal"),
        ("TTKOM", "Türk Telekom", "Telekomünikasyon"),
        ("HALKB", "Halkbank", "Bankacılık"),
        ("VAKBN", "Vakıfbank", "Bankacılık"),
        ("ENKAI", "Enka İnşaat", "İnşaat"),
        ("TCELL", "Turkcell", "Telekomünikasyon"),
        ("PGSUS", "Pegasus", "Ulaştırma"),
        ("SODA", "Soda Sanayii", "Kimya"),
        ("TAVHL", "TAV Havalimanları", "Ulaştırma"),
        ("KOZAL", "Koza Altın", "Madencilik"),
        ("KOZAA", "Koza Anadolu Metal", "Madencilik"),
        ("ARCLK", "Arçelik", "Dayanıklı Tüketim"),
        ("TOASO", "Tofaş", "Otomotiv"),
        ("FROTO", "Ford Otosan", "Otomotiv"),
        ("DOHOL", "Doğan Holding", "Holding"),
        ("MGROS", "Migros", "Perakende"),
        ("SOKM", "Şok Marketler", "Perakende")
    };

    public YahooFinanceBorsaProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<List<Hisse>> GetHisselerAsync()
    {
        var hisseler = new List<Hisse>();
        
        Console.WriteLine($"[BIST] Fetching {BistHisseler.Count} stocks from Yahoo Finance...");
        
        // Process in parallel batches of 5 for speed
        var batchSize = 5;
        var batches = BistHisseler.Select((s, i) => new { s, i })
            .GroupBy(x => x.i / batchSize)
            .Select(g => g.Select(x => x.s).ToList())
            .ToList();

        foreach (var batch in batches)
        {
            var tasks = batch.Select(symbol => GetHisseFromYahooAsync(symbol.Sembol, symbol.Ad, symbol.Sektor));
            var results = await Task.WhenAll(tasks);
            
            foreach (var result in results)
            {
                if (result != null)
                    hisseler.Add(result);
            }
        }

        Console.WriteLine($"[BIST] Successfully loaded {hisseler.Count}/{BistHisseler.Count} stocks");
        return hisseler;
    }

    public async Task<Hisse?> GetHisseAsync(string sembol)
    {
        var hisseInfo = BistHisseler.FirstOrDefault(h => h.Sembol == sembol);
        if (hisseInfo == default)
            return null;

        return await GetHisseFromYahooAsync(sembol, hisseInfo.Ad, hisseInfo.Sektor);
    }

    private async Task<Hisse?> GetHisseFromYahooAsync(string sembol, string ad, string sektor)
    {
        try
        {
            var url = $"https://query1.finance.yahoo.com/v8/finance/chart/{sembol}.IS?interval=1d&range=1d";
            
            var response = await _httpClient.GetStringAsync(url);
            var json = JObject.Parse(response);

            var quote = json["chart"]?["result"]?[0]?["indicators"]?["quote"]?[0];
            var meta = json["chart"]?["result"]?[0]?["meta"];

            if (quote == null || meta == null)
            {
                Console.WriteLine($"[BIST] No data for {sembol}");
                return null;
            }

            var currentPrice = (decimal?)meta["regularMarketPrice"] ?? 0m;
            if (currentPrice == 0)
            {
                Console.WriteLine($"[BIST] Zero price for {sembol}");
                return null;
            }

            var previousClose = (decimal?)meta["previousClose"] ?? currentPrice;
            var open = (decimal?)quote["open"]?[0] ?? currentPrice;
            var high = (decimal?)quote["high"]?[0] ?? currentPrice;
            var low = (decimal?)quote["low"]?[0] ?? currentPrice;
            var volume = (long?)quote["volume"]?[0] ?? 0L;

            var change = previousClose > 0 ? ((currentPrice - previousClose) / previousClose) * 100 : 0;

            return new Hisse
            {
                Sembol = sembol,
                Ad = ad,
                Sektor = sektor,
                GuncelFiyat = new Fiyat(currentPrice),
                AcilisFiyati = new Fiyat(open),
                GunlukYuksek = new Fiyat(high),
                GunlukDusuk = new Fiyat(low),
                Degisim = new YuzdelikDegisim(change),
                Hacim = new HacimBilgisi(volume),
                SonGuncelleme = DateTime.Now
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BIST] Error fetching {sembol}: {ex.Message}");
            return null;
        }
    }
    public Task<List<ChartDataPoint>> GetHistoryAsync(string sembol)
    {
        // Fallback or empty list for now as Bigpara is primary for charts
        return Task.FromResult(new List<ChartDataPoint>());
    }
}
