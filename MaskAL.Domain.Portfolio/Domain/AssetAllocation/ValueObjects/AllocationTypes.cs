using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.AssetAllocation.Services;

namespace MaskAL.Domain.Portfolio.Domain.AssetAllocation.ValueObjects;

/// <summary>
/// Allocation result.
/// </summary>
public sealed record AllocationResult
{
    public Guid UserId { get; init; }
    public Money TotalValue { get; init; }
    public IReadOnlyList<AssetAllocationItem> ByAsset { get; init; } = Array.Empty<AssetAllocationItem>();
    public IReadOnlyList<ClassAllocationItem> ByAssetClass { get; init; } = Array.Empty<ClassAllocationItem>();
    public DateTime CalculatedAtUtc { get; init; }
}

public sealed record AssetAllocationItem
{
    public Currency Asset { get; init; }
    public Money Value { get; init; }
    public decimal Percent { get; init; }
}

public sealed record ClassAllocationItem
{
    public AssetClass AssetClass { get; init; }
    public Money Value { get; init; }
    public decimal Percent { get; init; }
}

/// <summary>
/// Allocation target - hedef dağılım.
/// </summary>
public sealed record AllocationTarget
{
    public IReadOnlyList<ClassTargetItem> TargetAllocations { get; init; } = Array.Empty<ClassTargetItem>();
    public decimal TolerancePercent { get; init; } = 5m;

    public static AllocationTarget Conservative => new()
    {
        TargetAllocations = new[]
        {
            new ClassTargetItem { AssetClass = AssetClass.Stablecoin, TargetPercent = 50 },
            new ClassTargetItem { AssetClass = AssetClass.Crypto, TargetPercent = 30 },
            new ClassTargetItem { AssetClass = AssetClass.Fiat, TargetPercent = 20 }
        }
    };

    public static AllocationTarget Balanced => new()
    {
        TargetAllocations = new[]
        {
            new ClassTargetItem { AssetClass = AssetClass.Crypto, TargetPercent = 50 },
            new ClassTargetItem { AssetClass = AssetClass.Stablecoin, TargetPercent = 30 },
            new ClassTargetItem { AssetClass = AssetClass.Fiat, TargetPercent = 20 }
        }
    };

    public static AllocationTarget Aggressive => new()
    {
        TargetAllocations = new[]
        {
            new ClassTargetItem { AssetClass = AssetClass.Crypto, TargetPercent = 80 },
            new ClassTargetItem { AssetClass = AssetClass.Stablecoin, TargetPercent = 15 },
            new ClassTargetItem { AssetClass = AssetClass.Fiat, TargetPercent = 5 }
        }
    };
}

public sealed record ClassTargetItem
{
    public AssetClass AssetClass { get; init; }
    public decimal TargetPercent { get; init; }
}

/// <summary>
/// Rebalance recommendation.
/// </summary>
public sealed record RebalanceRecommendation
{
    public Guid UserId { get; init; }
    public IReadOnlyList<RebalanceAction> Actions { get; init; } = Array.Empty<RebalanceAction>();
    public bool IsRebalanceNeeded { get; init; }
    public DateTime CalculatedAtUtc { get; init; }
}

public sealed record RebalanceAction
{
    public AssetClass AssetClass { get; init; }
    public decimal CurrentPercent { get; init; }
    public decimal TargetPercent { get; init; }
    public decimal Deviation { get; init; }
    public Money RequiredChange { get; init; }
    public RebalanceActionType Action { get; init; }
}

public enum RebalanceActionType { Buy, Sell, Hold }
