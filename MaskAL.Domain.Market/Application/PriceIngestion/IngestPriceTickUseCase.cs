using System.Threading.Tasks;
using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;
using MaskAL.Domain.Market.Domain.PriceIngestion.Events;

namespace MaskAL.Domain.Market.Application.PriceIngestion;

/// <summary>
/// Gelen fiyat verisini işleme akışı.
/// </summary>
public class IngestPriceTickUseCase
{
    // Kafka veya Event Bus arayüzü (Arayüz Infrastructure katmanında tanımlanacak)
    // private readonly IEventBus _eventBus;

    public async Task ExecuteAsync(AssetPrice rawPrice)
    {
        // 1. Domain Doğrulaması
        if (!rawPrice.IsValid) return;

        // 2. Event Oluşturma
        var priceEvent = PriceReceivedEvent.FromDomain(rawPrice, Guid.NewGuid().ToString());

        // 3. Event fırlatma (Tüm sistem fiyatın geldiğini öğrenir)
        // await _eventBus.PublishAsync(priceEvent);

        await Task.CompletedTask;
    }
}