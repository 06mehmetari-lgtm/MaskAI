using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.AssetAllocation.Services;
using MaskAL.Domain.Portfolio.Domain.AssetAllocation.ValueObjects;

namespace MaskAL.Domain.Portfolio.Application.Rebalancing;

/// <summary>
/// Rebalancing use case - portföy yeniden dengeleme.
/// </summary>
public sealed class RebalancingUseCase
{
    private readonly IAssetAllocator _allocator;

    public RebalancingUseCase(IAssetAllocator allocator)
    {
        _allocator = allocator;
    }

    public RebalanceResult Execute(RebalanceRequest request)
    {
        // Get current allocation
        var current = _allocator.GetCurrentAllocation(request.UserId, request.CurrentPositions);

        // Suggest rebalance
        var recommendation = _allocator.SuggestRebalance(request.UserId, current, request.Target);

        return new RebalanceResult
        {
            UserId = request.UserId,
            CurrentAllocation = current,
            Recommendation = recommendation,
            TargetStrategy = GetStrategyName(request.Target)
        };
    }

    private static string GetStrategyName(AllocationTarget target) => target switch
    {
        _ when target == AllocationTarget.Conservative => "Conservative",
        _ when target == AllocationTarget.Balanced => "Balanced",
        _ when target == AllocationTarget.Aggressive => "Aggressive",
        _ => "Custom"
    };
}

public sealed record RebalanceRequest
{
    public Guid UserId { get; init; }
    public AllocationTarget Target { get; init; } = AllocationTarget.Balanced;
    public IReadOnlyList<AllocationInput> CurrentPositions { get; init; } = Array.Empty<AllocationInput>();
}

public sealed record RebalanceResult
{
    public Guid UserId { get; init; }
    public AllocationResult CurrentAllocation { get; init; }
    public RebalanceRecommendation Recommendation { get; init; }
    public string TargetStrategy { get; init; } = string.Empty;
}
