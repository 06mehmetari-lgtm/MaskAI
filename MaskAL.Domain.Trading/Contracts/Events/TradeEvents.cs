using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Contracts.Events;

/// <summary>
/// Trade executed event - order doldurulduğunda yayınlanır.
/// Cross-service iletişim için.
/// </summary>
public sealed record TradeExecutedEvent
{
    public Guid TradeId { get; init; } = Guid.NewGuid();
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public TradingPair Pair { get; init; }
    public OrderSide Side { get; init; }
    public ExchangeId Exchange { get; init; }
    public Quantity ExecutedQuantity { get; init; }
    public Price ExecutionPrice { get; init; }
    public Money TotalValue { get; init; }
    public Money Fees { get; init; }
    public DateTime ExecutedAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Order submitted event.
/// </summary>
public sealed record OrderSubmittedEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public ExchangeId Exchange { get; init; }
    public string ExchangeOrderId { get; init; } = string.Empty;
    public TradingPair Pair { get; init; }
    public OrderType Type { get; init; }
    public OrderSide Side { get; init; }
    public Quantity Quantity { get; init; }
    public Price? LimitPrice { get; init; }
    public DateTime SubmittedAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Order status changed event.
/// </summary>
public sealed record OrderStatusChangedEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public OrderStatus PreviousStatus { get; init; }
    public OrderStatus NewStatus { get; init; }
    public string? Reason { get; init; }
    public DateTime ChangedAtUtc { get; init; } = DateTime.UtcNow;
}
