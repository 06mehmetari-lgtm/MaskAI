using MaskAL.EventPlatform.EventSchemas.Base;
using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;

namespace MaskAL.Domain.Market.Domain.PriceIngestion.Events
{
    public record PriceReceivedEvent : IntegrationEvent
    {
        public required string Symbol { get; init; }
        public decimal Price { get; init; }
        public decimal Volume { get; init; }
        public required string Exchange { get; init; }

        public static PriceReceivedEvent FromDomain(AssetPrice price, string eventId)
        {
            return new PriceReceivedEvent
            {
                Symbol = price.Symbol,
                Price = price.Price,
                Volume = price.Volume,
                Exchange = price.Exchange
            };
        }
    }
}

