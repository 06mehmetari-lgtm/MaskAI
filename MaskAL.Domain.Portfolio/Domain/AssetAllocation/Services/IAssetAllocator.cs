using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.AssetAllocation.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.AssetAllocation.Services;

/// <summary>
/// Asset allocation service - varlık dağılımı.
/// </summary>
public interface IAssetAllocator
{
    AllocationResult GetCurrentAllocation(Guid userId, IEnumerable<AllocationInput> positions);
    RebalanceRecommendation SuggestRebalance(Guid userId, AllocationResult current, AllocationTarget target);
}

public sealed record AllocationInput
{
    public Currency Asset { get; init; }
    public Money MarketValue { get; init; }
    public AssetClass AssetClass { get; init; }
}

public enum AssetClass
{
    Crypto = 0,
    Stablecoin = 1,
    Fiat = 2,
    Stock = 3,
    Bond = 4,
    Commodity = 5
}

/// <summary>
/// Default asset allocator.
/// </summary>
public sealed class DefaultAssetAllocator : IAssetAllocator
{
    public AllocationResult GetCurrentAllocation(Guid userId, IEnumerable<AllocationInput> positions)
    {
        var positionList = positions.ToList();
        var totalValue = positionList.Sum(p => p.MarketValue.Amount);

        var byAsset = positionList
            .GroupBy(p => p.Asset)
            .Select(g => new AssetAllocationItem
            {
                Asset = g.Key,
                Value = Money.Of(g.Sum(x => x.MarketValue.Amount), Currency.TRY),
                Percent = totalValue > 0 ? g.Sum(x => x.MarketValue.Amount) / totalValue * 100 : 0
            }).ToList();

        var byClass = positionList
            .GroupBy(p => p.AssetClass)
            .Select(g => new ClassAllocationItem
            {
                AssetClass = g.Key,
                Value = Money.Of(g.Sum(x => x.MarketValue.Amount), Currency.TRY),
                Percent = totalValue > 0 ? g.Sum(x => x.MarketValue.Amount) / totalValue * 100 : 0
            }).ToList();

        return new AllocationResult
        {
            UserId = userId,
            TotalValue = Money.Of(totalValue, Currency.TRY),
            ByAsset = byAsset,
            ByAssetClass = byClass,
            CalculatedAtUtc = DateTime.UtcNow
        };
    }

    public RebalanceRecommendation SuggestRebalance(Guid userId, AllocationResult current, AllocationTarget target)
    {
        var actions = new List<RebalanceAction>();

        foreach (var targetItem in target.TargetAllocations)
        {
            var currentItem = current.ByAssetClass.FirstOrDefault(c => c.AssetClass == targetItem.AssetClass);
            var currentPercent = currentItem?.Percent ?? 0;
            var deviation = targetItem.TargetPercent - currentPercent;

            if (Math.Abs(deviation) > target.TolerancePercent)
            {
                actions.Add(new RebalanceAction
                {
                    AssetClass = targetItem.AssetClass,
                    CurrentPercent = currentPercent,
                    TargetPercent = targetItem.TargetPercent,
                    Deviation = deviation,
                    RequiredChange = Money.Of(current.TotalValue.Amount * deviation / 100, Currency.TRY),
                    Action = deviation > 0 ? RebalanceActionType.Buy : RebalanceActionType.Sell
                });
            }
        }

        return new RebalanceRecommendation
        {
            UserId = userId,
            Actions = actions,
            IsRebalanceNeeded = actions.Any(),
            CalculatedAtUtc = DateTime.UtcNow
        };
    }
}
