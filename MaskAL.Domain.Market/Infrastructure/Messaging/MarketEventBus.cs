using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.Market.Infrastructure.Messaging;

/// <summary>
/// Market katmanındaki olayları Kafka/EventPlatform'a fırlatan servis.
/// </summary>
public class MarketEventBus
{
    // Gerçek dünyada burada Confluent.Kafka kütüphanesi enjekte edilir.

    public async Task PublishAsync<T>(T @event) where T : IntegrationEvent
    {
        // 1. Event'i JSON'a çevir
        // 2. Kafka Topic'e (MarketTopics.PriceTickerUpdates) gönder
        // 3. Başarılı gönderimi logla
        await Task.CompletedTask;
        Console.WriteLine($"[KAFKA-PUSH] Event {@event.GetType().Name} fırlatıldı.");
    }
}