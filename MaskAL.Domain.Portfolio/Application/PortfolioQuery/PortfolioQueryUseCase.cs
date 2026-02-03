using MaskAL.Domain.Portfolio.Domain.PositionManagement.Aggregates;
using MaskAL.Domain.Portfolio.Domain.PnLCalculation.Services;
using MaskAL.Domain.Portfolio.Domain.PnLCalculation.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Portfolio.Application.PortfolioQuery;

/// <summary>
/// Portfolio query use case - portföy sorgulama.
/// </summary>
public sealed class PortfolioQueryUseCase
{
    private readonly IPnLCalculator _pnlCalculator;

    public PortfolioQueryUseCase(IPnLCalculator pnlCalculator)
    {
        _pnlCalculator = pnlCalculator;
    }

    public PortfolioSummary Execute(PortfolioQueryRequest request)
    {
        // TODO: Positions repository'den çek
        var positions = new List<PositionAggregate>();

        var totalValue = Money.Zero(Currency.TRY);
        var totalCost = Money.Zero(Currency.TRY);
        var totalUnrealizedPnL = Money.Zero(Currency.TRY);
        var totalRealizedPnL = Money.Zero(Currency.TRY);

        var positionSummaries = new List<PositionSummary>();

        foreach (var position in positions)
        {
            totalValue = totalValue + position.MarketValue;
            totalCost = totalCost + position.TotalCost;
            totalUnrealizedPnL = totalUnrealizedPnL + position.UnrealizedPnL;
            totalRealizedPnL = totalRealizedPnL + position.RealizedPnL;

            positionSummaries.Add(new PositionSummary
            {
                Asset = position.Asset,
                Quantity = position.TotalQuantity,
                AverageCost = position.AverageCost,
                CurrentPrice = position.CurrentPrice,
                MarketValue = position.MarketValue,
                UnrealizedPnL = position.UnrealizedPnL,
                UnrealizedPnLPercent = position.UnrealizedPnLPercent
            });
        }

        return new PortfolioSummary
        {
            UserId = request.UserId,
            TotalValue = totalValue,
            TotalCost = totalCost,
            TotalUnrealizedPnL = totalUnrealizedPnL,
            TotalRealizedPnL = totalRealizedPnL,
            TotalPnLPercent = totalCost.Amount > 0 ? (totalUnrealizedPnL.Amount / totalCost.Amount) * 100 : 0,
            PositionCount = positions.Count,
            Positions = positionSummaries,
            CalculatedAtUtc = DateTime.UtcNow
        };
    }
}

public sealed record PortfolioQueryRequest(Guid UserId, bool IncludeHistory = false);

public sealed record PortfolioSummary
{
    public Guid UserId { get; init; }
    public Money TotalValue { get; init; }
    public Money TotalCost { get; init; }
    public Money TotalUnrealizedPnL { get; init; }
    public Money TotalRealizedPnL { get; init; }
    public decimal TotalPnLPercent { get; init; }
    public int PositionCount { get; init; }
    public IReadOnlyList<PositionSummary> Positions { get; init; } = Array.Empty<PositionSummary>();
    public DateTime CalculatedAtUtc { get; init; }
}

public sealed record PositionSummary
{
    public Currency Asset { get; init; }
    public AssetAmount Quantity { get; init; }
    public Money AverageCost { get; init; }
    public Money CurrentPrice { get; init; }
    public Money MarketValue { get; init; }
    public Money UnrealizedPnL { get; init; }
    public decimal UnrealizedPnLPercent { get; init; }
}
