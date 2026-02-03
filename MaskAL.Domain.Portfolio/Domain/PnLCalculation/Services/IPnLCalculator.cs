using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.PnLCalculation.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.PnLCalculation.Services;

/// <summary>
/// P&L Calculator - Kar/Zarar hesaplama.
/// </summary>
public interface IPnLCalculator
{
    PnLResult Calculate(PnLContext context);
    DailyPnL CalculateDaily(Guid userId, DateTime date);
    PeriodPnL CalculatePeriod(Guid userId, DateTime from, DateTime to);
}

/// <summary>
/// P&L hesaplama context.
/// </summary>
public sealed record PnLContext
{
    public Guid UserId { get; init; }
    public Currency Asset { get; init; }
    public AssetAmount Quantity { get; init; }
    public Money CostBasis { get; init; }
    public Money CurrentPrice { get; init; }
}

/// <summary>
/// Default P&L calculator.
/// </summary>
public sealed class DefaultPnLCalculator : IPnLCalculator
{
    public PnLResult Calculate(PnLContext context)
    {
        var currentValue = Money.Of(context.CurrentPrice.Amount * context.Quantity.Value, context.CurrentPrice.Currency);
        var unrealizedPnL = currentValue - context.CostBasis;
        var unrealizedPercent = context.CostBasis.Amount > 0
            ? (unrealizedPnL.Amount / context.CostBasis.Amount) * 100
            : 0;

        return new PnLResult
        {
            UserId = context.UserId,
            Asset = context.Asset,
            CostBasis = context.CostBasis,
            CurrentValue = currentValue,
            UnrealizedPnL = unrealizedPnL,
            UnrealizedPnLPercent = unrealizedPercent,
            CalculatedAtUtc = DateTime.UtcNow
        };
    }

    public DailyPnL CalculateDaily(Guid userId, DateTime date)
    {
        // Placeholder - gerçek implementasyonda position history'den hesaplanır
        return new DailyPnL
        {
            UserId = userId,
            Date = date.Date,
            StartingValue = Money.Zero(Currency.TRY),
            EndingValue = Money.Zero(Currency.TRY),
            DailyChange = Money.Zero(Currency.TRY),
            DailyChangePercent = 0
        };
    }

    public PeriodPnL CalculatePeriod(Guid userId, DateTime from, DateTime to)
    {
        return new PeriodPnL
        {
            UserId = userId,
            FromDate = from,
            ToDate = to,
            TotalPnL = Money.Zero(Currency.TRY),
            TotalPnLPercent = 0,
            DailyBreakdown = Array.Empty<DailyPnL>()
        };
    }
}
