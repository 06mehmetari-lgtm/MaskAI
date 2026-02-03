using System.Collections.Generic;
using System.Threading.Tasks;
using MaskAL.Domain.Market.Domain.VolatilityEngine.Services;
using MaskAL.Domain.Market.Domain.MarketAnomaly.Services;

namespace MaskAL.Domain.Market.Application.Analytics;

public class RunMarketAnalyticsUseCase
{
    private readonly VolatilityCalculationService _volatilityService;
    private readonly MarketAnomalyDetector _anomalyDetector;

    public RunMarketAnalyticsUseCase(
        VolatilityCalculationService volatilityService,
        MarketAnomalyDetector anomalyDetector)
    {
        _volatilityService = volatilityService;
        _anomalyDetector = anomalyDetector;
    }

    public async Task ExecuteAsync(string symbol, List<decimal> priceHistory)
    {
        // 1. Oynaklık Analizi
        var metric = _volatilityService.CalculateStandardDeviation(symbol, priceHistory, TimeSpan.FromMinutes(15));

        // 2. Anomali Tespiti
        if (priceHistory.Count >= 2)
        {
            var currentPrice = priceHistory.Last();
            var prevPrice = priceHistory[^2];

            var anomalyResult = _anomalyDetector.DetectFlashCrash(symbol, currentPrice, prevPrice);

            if (anomalyResult.IsActionRequired)
            {
                // TODO: KRİTİK! İşlemleri durduracak event fırlatılmalı.
            }
        }

        await Task.CompletedTask;
    }
}