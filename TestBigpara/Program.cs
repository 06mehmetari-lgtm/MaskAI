using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace TestBigpara
{
    class Program
    {
        static async Task Main(string[] args)
        {
            var codes = new List<string> { "THYAO", "GARAN", "AKBNK", "ASELS", "SISE", "KCHOL", "SAHOL", "BIMAS", "TCELL", "TUPRS", "EREGL", "FROTO", "YKBNK", "ISCTR", "VAKBN", "HALKB", "PETKM", "ARCLK", "EKGYO", "DOHOL" }; // 20 items
            // Duplicate to make 100
            for(int i=0; i<4; i++) codes.AddRange(codes.Take(20).ToList());

            Console.WriteLine($"Testing fetch for {codes.Count} items...");

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
            client.DefaultRequestHeaders.Add("Referer", "http://bigpara.hurriyet.com.tr/");

            // Warmup
            await client.GetStringAsync($"https://bigpara.hurriyet.com.tr/api/v1/borsa/hisseyuzeysel/THYAO");

            var sw = Stopwatch.StartNew();
            var bag = new ConcurrentBag<string>();

            var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 20 };

            await Parallel.ForEachAsync(codes, parallelOptions, async (code, ct) =>
            {
                try
                {
                    var url = $"https://bigpara.hurriyet.com.tr/api/v1/borsa/hisseyuzeysel/{code}";
                    var response = await client.GetStringAsync(url, ct);
                    if (response.Contains(code)) bag.Add(code);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error {code}: {ex.Message}");
                }
            });

            sw.Stop();
            Console.WriteLine($"Fetched {bag.Count} items in {sw.ElapsedMilliseconds}ms");
        }
    }
}
