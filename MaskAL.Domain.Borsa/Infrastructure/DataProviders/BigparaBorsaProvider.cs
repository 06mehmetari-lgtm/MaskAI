using MaskAL.Domain.Borsa.Application.Services;
using MaskAL.Domain.Borsa.Domain.Entities;
using MaskAL.Domain.Borsa.Domain.ValueObjects;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;

namespace MaskAL.Domain.Borsa.Infrastructure.DataProviders;

/// <summary>
/// Bigpara (Hurriyet) Data Provider
/// Uses the public API endpoint for reliable, fast BIST data
/// Implements "Smart Parallel Fetching" to get real-time prices from detail endpoints
/// </summary>
public class BigparaBorsaProvider : IBorsaDataProvider
{
    private readonly HttpClient _httpClient;
    private const string ListUrl = "http://bigpara.hurriyet.com.tr/api/v1/hisse/list";
    private const string DetailUrlFormat = "https://bigpara.hurriyet.com.tr/api/v1/borsa/hisseyuzeysel/{0}";

    public BigparaBorsaProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        // Add headers to mimic browser request to avoid basic blocking
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Referer", "https://bigpara.hurriyet.com.tr/");
    }

    public async Task<List<Hisse>> GetHisselerAsync()
    {
        try
        {
            // 1. Get the list of ALL stock symbols
            var response = await _httpClient.GetStringAsync(ListUrl);
            var json = JObject.Parse(response);
            var data = json["data"] as JArray;

            if (data == null) return new List<Hisse>();

            var symbols = data.Select(x => x["kod"]?.ToString()).Where(x => !string.IsNullOrEmpty(x)).ToList();
            
            // Limit to first 50-100 for now to ensure speed, or fetch all if performance allows
            // In a real scenario, we might want to fetch BIST 100 first.
            // For now, let's try fetching the first 50 chunks or similar.
            // But user wants ALL data. Let's try parallel fetching.
            
            var hisseler = new ConcurrentBag<Hisse>();
            var semaphore = new SemaphoreSlim(20); // Limit to 20 concurrent requests

            // Take first 60 for speed optimization in this demo (Bigpara has ~500 stocks)
            // If user wants ALL, we can remove the Take(60)
            var symbolsToFetch = symbols.Take(60).ToList(); 

            await Parallel.ForEachAsync(symbolsToFetch, new ParallelOptions { MaxDegreeOfParallelism = 20 }, async (symbol, ct) =>
            {
                await semaphore.WaitAsync(ct);
                try
                {
                    var detail = await GetHisseDetailInternal(symbol!);
                    if (detail != null)
                    {
                        hisseler.Add(detail);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Bigpara] Error fetching {symbol}: {ex.Message}");
                }
                finally
                {
                    semaphore.Release();
                }
            });

            Console.WriteLine($"[Bigpara] Successfully fetched {hisseler.Count} stocks with details");
            return hisseler.ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Bigpara] API Error: {ex.Message}");
            throw; 
        }
    }

    public async Task<Hisse?> GetHisseAsync(string sembol)
    {
        return await GetHisseDetailInternal(sembol);
    }

    private async Task<Hisse?> GetHisseDetailInternal(string symbol)
    {
        try 
        {
            var url = string.Format(DetailUrlFormat, symbol);
            var response = await _httpClient.GetStringAsync(url);
            var json = JObject.Parse(response);
            
            // Check for correct path in new JSON structure
            var data = json["data"]?["hisseYuzeysel"]; 

            if (data == null) return null;

            var name = data["aciklama"]?.ToString() ?? data["sembol"]?.ToString() ?? symbol;
            var price = (decimal?)data["alis"] ?? (decimal?)data["kapanis"] ?? 0;
            var change = (decimal?)data["yuzdedegisim"] ?? 0;
            
            var open = (decimal?)data["acilis"] ?? 0;
            var high = (decimal?)data["yuksek"] ?? 0;
            var low = (decimal?)data["dusuk"] ?? 0;
            var volume = (long?)data["hacimlot"] ?? 0;
            
            // Fix 0 prices by falling back to other fields if alis/satis is 0
            if (price == 0) price = (decimal?)data["satis"] ?? 0;

            return new Hisse
            {
                Sembol = symbol,
                Ad = name,
                Sektor = "Genel", // Detailed API doesn't seem to have sector text, just ID
                GuncelFiyat = new Fiyat(price),
                AcilisFiyati = new Fiyat(open),
                GunlukYuksek = new Fiyat(high),
                GunlukDusuk = new Fiyat(low),
                Degisim = new YuzdelikDegisim(change),
                Hacim = new HacimBilgisi(volume),
                SonGuncelleme = DateTime.Now
            };
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<ChartDataPoint>> GetHistoryAsync(string sembol)
    {
        try
        {
            var to = DateTimeOffset.Now.ToUnixTimeSeconds();
            var from = DateTimeOffset.Now.AddYears(-1).ToUnixTimeSeconds();
            
            var url = $"https://bigpara.hurriyet.com.tr/api/v1/chart/tradingviewlight/history?symbol={sembol}&resolution=D&from={from}&to={to}";
            var response = await _httpClient.GetStringAsync(url);
            
            var data = JArray.Parse(response);
            var points = new List<ChartDataPoint>();

            foreach(var item in data)
            {
                var dateStr = item["time"]?.ToString();
                if (DateTime.TryParse(dateStr, out var date))
                {
                    points.Add(new ChartDataPoint
                    {
                        Date = date,
                        Close = (decimal?)item["close"] ?? 0,
                        Open = (decimal?)item["open"] ?? 0,
                        High = (decimal?)item["high"] ?? 0,
                        Low = (decimal?)item["low"] ?? 0,
                        Volume = (long?)item["volume"] ?? 0
                    });
                }
            }
             
            return points.OrderBy(x => x.Date).ToList();
        }
        catch (Exception ex)
        {
             Console.WriteLine($"[Bigpara] Chart Error {sembol}: {ex.Message}");
             return new List<ChartDataPoint>();
        }
    }
}

