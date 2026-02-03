using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Portfolio.Contracts.Events;

/// <summary>
/// Portfolio rebalanced event.
/// </summary>
public sealed record PortfolioRebalancedEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    public string Strategy { get; init; } = string.Empty;
    public int ActionsCount { get; init; }
    public Money TotalValueAffected { get; init; }
}

/// <summary>
/// Position opened event.
/// </summary>
public sealed record PositionOpenedEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public Guid PositionId { get; init; }
    public Currency Asset { get; init; }
    public AssetAmount Quantity { get; init; }
    public Money Cost { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Position closed event.
/// </summary>
public sealed record PositionClosedEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public Guid PositionId { get; init; }
    public Currency Asset { get; init; }
    public Money RealizedPnL { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Portfolio value changed event.
/// </summary>
public sealed record PortfolioValueChangedEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public Money PreviousValue { get; init; }
    public Money NewValue { get; init; }
    public decimal ChangePercent { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}
