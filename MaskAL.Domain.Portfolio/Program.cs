using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MaskAL.Domain.Portfolio
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== MaskAL Portfolio Management System ===\n");

            // 1. Veri Kaynağından (veya API'den) gelen fiyat verisi
            var btcPrice = new AssetPrice
            {
                Symbol = "BTCUSDT",
                Price = 65000.50m,
                Volume = 1200.5m,
                Exchange = "Binance"
            };

            // 2. Kullanıcının cüzdanındaki miktar (Örnek: 0.5 BTC)
            decimal userBalance = 0.5m;

            // 3. Hesaplama 
            // NOT: Implicit operator sayesinde 'btcPrice' doğrudan decimal gibi davranabilir
            decimal totalValue = userBalance * btcPrice;

            // 4. Ekrana Yazdırma
            DisplayPortfolioInfo(btcPrice, userBalance, totalValue);
        }

        static void DisplayPortfolioInfo(AssetPrice asset, decimal balance, decimal total)
        {
            if (!asset.IsValid)
            {
                Console.WriteLine("Hata: Geçersiz fiyat verisi!");
                return;
            }

            Console.WriteLine($"Varlık: {asset.Symbol}");
            Console.WriteLine($"Borsa: {asset.Exchange}");
            Console.WriteLine($"Anlık Fiyat: {asset.Price:C2}");
            Console.WriteLine($"Miktar: {balance}");
            Console.WriteLine("-------------------------------");
            Console.WriteLine($"Toplam Değer: {total:C2}");
        }
    }
}