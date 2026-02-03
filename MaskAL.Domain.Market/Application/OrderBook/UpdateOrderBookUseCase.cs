using System.Threading.Tasks;
using MaskAL.Domain.Market.Domain.OrderBook.Aggregates;

namespace MaskAL.Domain.Market.Application.OrderBook;

public class UpdateOrderBookUseCase
{
    public async Task ExecuteAsync(string symbol, string side, decimal price, decimal amount)
    {
        // 1. Aggregate'i yükle (Bellekten veya Cache'den)
        // Örn: var aggregate = await _repository.GetBySymbolAsync(symbol);
        var aggregate = new OrderBookAggregate(symbol); // Simülasyon

        // 2. Güncellemeyi uygula (Domain Logic)
        aggregate.ApplyUpdate(side, price, amount);

        // 3. Değişikliği logla veya Event fırlat
        var updateEvent = aggregate.CreateSnapshotEvent();

        // 4. Spread Kontrolü (Enterprise Discipline)
        var spread = aggregate.GetSpread();
        if (spread < 0)
        {
            // Negatif spread bir anomali veya arbitraj fırsatıdır!
        }

        await Task.CompletedTask;
    }
}