using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.RiskExposure.Services;

namespace MaskAL.Domain.Portfolio.Domain.RiskExposure.ValueObjects;

public enum RiskLevel { Low, Medium, High, Critical }
public enum ConcentrationLevel { Low, Moderate, High, VeryHigh }

/// <summary>
/// Risk exposure raporu.
/// </summary>
public sealed record ExposureReport
{
    public Guid UserId { get; init; }
    public Money TotalPortfolioValue { get; init; }
    public IReadOnlyList<AssetExposure> Exposures { get; init; } = Array.Empty<AssetExposure>();
    public RiskLevel OverallRiskLevel { get; init; }
    public AssetExposure? LargestExposure { get; init; }
    public DateTime CalculatedAtUtc { get; init; }
}

/// <summary>
/// Asset exposure - varlık bazlı risk.
/// </summary>
public sealed record AssetExposure
{
    public Currency Asset { get; init; }
    public Money MarketValue { get; init; }
    public decimal PercentOfPortfolio { get; init; }
    public decimal VolatilityContribution { get; init; }
}

/// <summary>
/// Concentration risk - yoğunlaşma riski.
/// </summary>
public sealed record ConcentrationRisk
{
    public Guid UserId { get; init; }
    public decimal HHI { get; init; } // Herfindahl-Hirschman Index
    public ConcentrationLevel Level { get; init; }
    public IReadOnlyList<ExposureInput> TopHoldings { get; init; } = Array.Empty<ExposureInput>();
}

/// <summary>
/// Market risk - piyasa riski.
/// </summary>
public sealed record MarketRisk
{
    public Guid UserId { get; init; }
    public decimal PortfolioVolatility { get; init; }
    public decimal MarketVolatility { get; init; }
    public Money VaR95 { get; init; }
    public double BetaToMarket { get; init; }
}
