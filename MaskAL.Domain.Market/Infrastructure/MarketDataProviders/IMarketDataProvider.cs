using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;

namespace MaskAL.Domain.Market.Infrastructure.MarketDataProviders;

/// <summary>
/// Dış borsa sağlayıcıları için temel kontrat.
/// </summary>
public interface IMarketDataProvider
{
    string ProviderName { get; }
    IAsyncEnumerable<AssetPrice> GetLivePriceStreamAsync(string[] symbols, CancellationToken ct);
}