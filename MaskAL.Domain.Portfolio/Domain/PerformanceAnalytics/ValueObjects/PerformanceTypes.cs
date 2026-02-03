using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.PerformanceAnalytics.ValueObjects;

/// <summary>
/// Performans raporu.
/// </summary>
public sealed record PerformanceReport
{
    public Guid UserId { get; init; }
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }

    // Returns
    public decimal TotalReturnPercent { get; init; }
    public decimal AnnualizedReturnPercent { get; init; }

    // Risk
    public decimal VolatilityPercent { get; init; }
    public decimal MaxDrawdownPercent { get; init; }

    // Risk-adjusted
    public decimal SharpeRatio { get; init; }
    public decimal SortinoRatio { get; init; }

    // Trading
    public decimal WinRate { get; init; }
    public decimal ProfitFactor { get; init; }
    public int TotalTrades { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    /// <summary>
    /// Performans değerlendirmesi.
    /// </summary>
    public PerformanceGrade Grade => SharpeRatio switch
    {
        >= 2 => PerformanceGrade.Excellent,
        >= 1 => PerformanceGrade.Good,
        >= 0.5m => PerformanceGrade.Average,
        >= 0 => PerformanceGrade.BelowAverage,
        _ => PerformanceGrade.Poor
    };
}

public enum PerformanceGrade
{
    Excellent,
    Good,
    Average,
    BelowAverage,
    Poor
}

/// <summary>
/// Benchmark karşılaştırma.
/// </summary>
public sealed record BenchmarkComparison
{
    public string BenchmarkName { get; init; } = string.Empty;
    public decimal BenchmarkReturnPercent { get; init; }
    public decimal PortfolioReturnPercent { get; init; }
    public decimal AlphaPercent { get; init; }
    public decimal Beta { get; init; }
    public decimal TrackingError { get; init; }
    public decimal InformationRatio { get; init; }
}
