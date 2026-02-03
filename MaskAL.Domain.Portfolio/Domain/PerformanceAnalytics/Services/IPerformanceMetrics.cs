using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.PnLCalculation.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.PerformanceAnalytics.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.PerformanceAnalytics.Services;

/// <summary>
/// Performance metrics - portföy performans analizi.
/// </summary>
public interface IPerformanceMetrics
{
    PerformanceReport Calculate(Guid userId, PerformanceContext context);
}

public sealed record PerformanceContext
{
    public Guid UserId { get; init; }
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
    public Money InitialValue { get; init; }
    public Money FinalValue { get; init; }
    public IReadOnlyList<DailyPnL> DailyReturns { get; init; } = Array.Empty<DailyPnL>();
    public decimal RiskFreeRate { get; init; } = 0.05m; // %5 risksiz faiz (TCMB)
}

/// <summary>
/// Default performance calculator.
/// </summary>
public sealed class DefaultPerformanceMetrics : IPerformanceMetrics
{
    public PerformanceReport Calculate(Guid userId, PerformanceContext context)
    {
        var totalReturn = CalculateTotalReturn(context.InitialValue, context.FinalValue);
        var annualizedReturn = AnnualizeReturn(totalReturn, context.FromDate, context.ToDate);
        var volatility = CalculateVolatility(context.DailyReturns);
        var sharpeRatio = CalculateSharpeRatio(annualizedReturn, volatility, context.RiskFreeRate);
        var maxDrawdown = CalculateMaxDrawdown(context.DailyReturns);

        return new PerformanceReport
        {
            UserId = userId,
            FromDate = context.FromDate,
            ToDate = context.ToDate,
            TotalReturnPercent = totalReturn,
            AnnualizedReturnPercent = annualizedReturn,
            VolatilityPercent = volatility,
            SharpeRatio = sharpeRatio,
            MaxDrawdownPercent = maxDrawdown,
            WinRate = CalculateWinRate(context.DailyReturns),
            ProfitFactor = CalculateProfitFactor(context.DailyReturns),
            CalculatedAtUtc = DateTime.UtcNow
        };
    }

    private static decimal CalculateTotalReturn(Money initial, Money final)
    {
        if (initial.Amount <= 0) return 0;
        return ((final.Amount - initial.Amount) / initial.Amount) * 100;
    }

    private static decimal AnnualizeReturn(decimal totalReturn, DateTime from, DateTime to)
    {
        var days = (to - from).TotalDays;
        if (days <= 0) return 0;
        return totalReturn * (365m / (decimal)days);
    }

    private static decimal CalculateVolatility(IReadOnlyList<DailyPnL> returns)
    {
        if (returns.Count < 2) return 0;

        var dailyReturns = returns.Select(r => (double)r.DailyChangePercent).ToList();
        var avg = dailyReturns.Average();
        var variance = dailyReturns.Sum(r => Math.Pow(r - avg, 2)) / (dailyReturns.Count - 1);
        var dailyStdDev = Math.Sqrt(variance);

        // Annualize (sqrt of trading days)
        return (decimal)(dailyStdDev * Math.Sqrt(252));
    }

    private static decimal CalculateSharpeRatio(decimal annualReturn, decimal volatility, decimal riskFreeRate)
    {
        if (volatility <= 0) return 0;
        return (annualReturn - riskFreeRate * 100) / volatility;
    }

    private static decimal CalculateMaxDrawdown(IReadOnlyList<DailyPnL> returns)
    {
        if (returns.Count == 0) return 0;

        decimal peak = 0;
        decimal maxDrawdown = 0;
        decimal cumulative = 0;

        foreach (var r in returns)
        {
            cumulative += r.DailyChangePercent;
            if (cumulative > peak) peak = cumulative;
            var drawdown = peak - cumulative;
            if (drawdown > maxDrawdown) maxDrawdown = drawdown;
        }

        return maxDrawdown;
    }

    private static decimal CalculateWinRate(IReadOnlyList<DailyPnL> returns)
    {
        if (returns.Count == 0) return 0;
        var wins = returns.Count(r => r.DailyChange.IsPositive);
        return (decimal)wins / returns.Count * 100;
    }

    private static decimal CalculateProfitFactor(IReadOnlyList<DailyPnL> returns)
    {
        var gains = returns.Where(r => r.DailyChange.IsPositive).Sum(r => r.DailyChange.Amount);
        var losses = returns.Where(r => r.DailyChange.IsNegative).Sum(r => Math.Abs(r.DailyChange.Amount));
        return losses > 0 ? gains / losses : gains > 0 ? decimal.MaxValue : 0;
    }
}
