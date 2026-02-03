namespace MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects
{
    public class AssetPrice
    {
        public string Symbol { get; init; } = default!;
        public decimal Price { get; init; }
        public decimal Volume { get; init; }
        public string Exchange { get; init; } = default!;

        // Domain doğrulama
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Symbol) &&
            Price > 0 &&
            Volume > 0 &&
            !string.IsNullOrWhiteSpace(Exchange);
    }
}
