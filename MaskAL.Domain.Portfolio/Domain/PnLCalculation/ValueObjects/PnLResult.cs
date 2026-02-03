using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.PnLCalculation.ValueObjects;

/// <summary>
/// P&L hesaplama sonucu.
/// </summary>
public sealed record PnLResult
{
    public Guid UserId { get; init; }
    public Currency Asset { get; init; }
    public Money CostBasis { get; init; }
    public Money CurrentValue { get; init; }
    public Money UnrealizedPnL { get; init; }
    public decimal UnrealizedPnLPercent { get; init; }
    public Money RealizedPnL { get; init; } = Money.Zero(Currency.TRY);
    public DateTime CalculatedAtUtc { get; init; }

    public bool IsProfit => UnrealizedPnL.IsPositive;
    public bool IsLoss => UnrealizedPnL.IsNegative;
}

/// <summary>
/// Günlük P&L.
/// </summary>
public sealed record DailyPnL
{
    public Guid UserId { get; init; }
    public DateTime Date { get; init; }
    public Money StartingValue { get; init; }
    public Money EndingValue { get; init; }
    public Money DailyChange { get; init; }
    public decimal DailyChangePercent { get; init; }
}

/// <summary>
/// Dönemsel P&L.
/// </summary>
public sealed record PeriodPnL
{
    public Guid UserId { get; init; }
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
    public Money TotalPnL { get; init; }
    public decimal TotalPnLPercent { get; init; }
    public IReadOnlyList<DailyPnL> DailyBreakdown { get; init; } = Array.Empty<DailyPnL>();
}

/// <summary>
/// P&L contribution - hangi pozisyon ne kadar katkı sağladı.
/// </summary>
public sealed record PnLContribution
{
    public Currency Asset { get; init; }
    public Money PnLAmount { get; init; }
    public decimal ContributionPercent { get; init; }
    public bool IsTopContributor { get; init; }
}
