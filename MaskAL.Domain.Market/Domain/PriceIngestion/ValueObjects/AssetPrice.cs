namespace MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects
{
    public record AssetPrice
    {
        public string Symbol { get; init; } = default!;
        public decimal Price { get; init; }
        public decimal Volume { get; init; }
        public string Exchange { get; init; } = default!;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Symbol) &&
            Price > 0 &&
            Volume > 0 &&
            !string.IsNullOrWhiteSpace(Exchange);

        public static implicit operator decimal(AssetPrice asset) => asset.Price;
    }
}
 