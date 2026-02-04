using MaskAL.Domain.Borsa.Application.Services;
using MaskAL.Domain.Borsa.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace MaskAL.Domain.Borsa.Infrastructure.DataProviders;

public class CompositeBorsaProvider : IBorsaDataProvider
{
    private readonly IEnumerable<IBorsaDataProvider> _providers;
    private readonly ILogger<CompositeBorsaProvider> _logger;

    public CompositeBorsaProvider(IEnumerable<IBorsaDataProvider> providers, ILogger<CompositeBorsaProvider> logger)
    {
        _providers = providers;
        _logger = logger;
    }

    public async Task<List<Hisse>> GetHisselerAsync()
    {
        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.GetHisselerAsync();
                if (result != null && result.Count > 0)
                {
                    _logger.LogInformation($"Data fetched successfully from {provider.GetType().Name}");
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Provider {provider.GetType().Name} failed: {ex.Message}");
                continue;
            }
        }

        _logger.LogError("All providers failed to fetch stock data.");
        return new List<Hisse>();
    }

    public async Task<Hisse?> GetHisseAsync(string sembol)
    {
        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.GetHisseAsync(sembol);
                if (result != null)
                {
                    return result;
                }
            }
            catch
            {
                continue;
            }
        }
        return null;
    }

    public async Task<List<ChartDataPoint>> GetHistoryAsync(string sembol)
    {
        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.GetHistoryAsync(sembol);
                if (result != null && result.Count > 0) return result;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch history for {Sembol} from a provider", sembol);
            }
        }
        return new List<ChartDataPoint>();
    }
}
