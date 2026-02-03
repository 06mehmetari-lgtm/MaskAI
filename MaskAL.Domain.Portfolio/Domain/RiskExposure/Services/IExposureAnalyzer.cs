using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.RiskExposure.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.RiskExposure.Services;

/// <summary>
/// Risk exposure analyzer - portföy risk analizi.
/// </summary>
public interface IExposureAnalyzer
{
    ExposureReport Analyze(Guid userId, IEnumerable<ExposureInput> positions);
    ConcentrationRisk CalculateConcentration(Guid userId, IEnumerable<ExposureInput> positions);
    MarketRisk CalculateMarketRisk(Guid userId, IEnumerable<ExposureInput> positions, decimal volatility);
}

public sealed record ExposureInput
{
    public Currency Asset { get; init; }
    public Money MarketValue { get; init; }
    public decimal VolatilityPercent { get; init; }
    public decimal CorrelationWithMarket { get; init; }
}

/// <summary>
/// Default exposure analyzer.
/// </summary>
public sealed class DefaultExposureAnalyzer : IExposureAnalyzer
{
    public ExposureReport Analyze(Guid userId, IEnumerable<ExposureInput> positions)
    {
        var positionList = positions.ToList();
        var totalValue = positionList.Sum(p => p.MarketValue.Amount);

        var exposures = positionList.Select(p => new AssetExposure
        {
            Asset = p.Asset,
            MarketValue = p.MarketValue,
            PercentOfPortfolio = totalValue > 0 ? (p.MarketValue.Amount / totalValue) * 100 : 0,
            VolatilityContribution = p.VolatilityPercent * (p.MarketValue.Amount / (totalValue > 0 ? totalValue : 1))
        }).ToList();

        var overallRisk = CalculateOverallRisk(exposures);

        return new ExposureReport
        {
            UserId = userId,
            TotalPortfolioValue = Money.Of(totalValue, Currency.TRY),
            Exposures = exposures,
            OverallRiskLevel = overallRisk,
            LargestExposure = exposures.OrderByDescending(e => e.PercentOfPortfolio).FirstOrDefault(),
            CalculatedAtUtc = DateTime.UtcNow
        };
    }

    public ConcentrationRisk CalculateConcentration(Guid userId, IEnumerable<ExposureInput> positions)
    {
        var positionList = positions.ToList();
        var totalValue = positionList.Sum(p => p.MarketValue.Amount);

        // Herfindahl-Hirschman Index (HHI) hesapla
        var hhi = positionList.Sum(p =>
        {
            var share = totalValue > 0 ? p.MarketValue.Amount / totalValue : 0;
            return share * share;
        });

        var concentrationLevel = hhi switch
        {
            > 0.5m => ConcentrationLevel.VeryHigh,
            > 0.3m => ConcentrationLevel.High,
            > 0.15m => ConcentrationLevel.Moderate,
            _ => ConcentrationLevel.Low
        };

        return new ConcentrationRisk
        {
            UserId = userId,
            HHI = hhi,
            Level = concentrationLevel,
            TopHoldings = positionList.OrderByDescending(p => p.MarketValue.Amount).Take(5).ToList()
        };
    }

    public MarketRisk CalculateMarketRisk(Guid userId, IEnumerable<ExposureInput> positions, decimal marketVolatility)
    {
        var positionList = positions.ToList();
        var totalValue = positionList.Sum(p => p.MarketValue.Amount);

        // Simplified VaR calculation (95% confidence)
        var portfolioVolatility = positionList.Sum(p =>
            p.VolatilityPercent * (p.MarketValue.Amount / (totalValue > 0 ? totalValue : 1)));

        var var95 = totalValue * portfolioVolatility * 1.645m / 100;

        return new MarketRisk
        {
            UserId = userId,
            PortfolioVolatility = portfolioVolatility,
            MarketVolatility = marketVolatility,
            VaR95 = Money.Of(var95, Currency.TRY),
            BetaToMarket = positionList.Average(p => (double)p.CorrelationWithMarket)
        };
    }

    private static RiskLevel CalculateOverallRisk(List<AssetExposure> exposures)
    {
        var maxConcentration = exposures.Any() ? exposures.Max(e => e.PercentOfPortfolio) : 0;
        var avgVolatility = exposures.Any() ? exposures.Average(e => (double)e.VolatilityContribution) : 0;

        return (maxConcentration, avgVolatility) switch
        {
            ( > 50, _) => RiskLevel.High,
            ( > 30, > 20) => RiskLevel.High,
            ( > 30, _) => RiskLevel.Medium,
            ( > 20, > 15) => RiskLevel.Medium,
            _ => RiskLevel.Low
        };
    }
}
