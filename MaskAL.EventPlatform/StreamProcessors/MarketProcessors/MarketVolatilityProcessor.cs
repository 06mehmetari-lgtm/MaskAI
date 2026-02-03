using System;
using System.Threading.Tasks;
using MaskAL.EventPlatform.EventSchemas.Trading;

namespace MaskAL.EventPlatform.StreamProcessors.MarketProcessors;

/// <summary>
/// Gelen işlem verilerini dinleyip piyasa oynaklığını (Volatility) hesaplar.
/// </summary>
public class MarketVolatilityProcessor
{
    public string ProcessorName => "VolatilityCalculator-V1";

    public async Task ProcessEventAsync(TradeExecutedEvent tradeEvent)
    {
        // 1. Gelen veriyi logla
        Console.WriteLine($"[Stream] İşlem algılandı: {tradeEvent.Symbol} - Fiyat: {tradeEvent.Price}");

        // 2. Basit Volatilite Kontrolü (Simülasyon)
        if (tradeEvent.Price > 100000) // Örnek eşik
        {
            // Buradan AI Topic'ine "Fiyat çok yükseldi" sinyali gönderilir.
            await PublishVolatilityAlertAsync(tradeEvent.Symbol, "HIGH_PRICE_ALERT");
        }

        // 3. Veritabanına yazma işlemleri burada yapılır (TimeSeries DB)
        await Task.CompletedTask;
    }

    private Task PublishVolatilityAlertAsync(string symbol, string alertType)
    {
        Console.WriteLine($"[ALERT] {symbol} için {alertType} üretildi!");
        return Task.CompletedTask;
    }
}