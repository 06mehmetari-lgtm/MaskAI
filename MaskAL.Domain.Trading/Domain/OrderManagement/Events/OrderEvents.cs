using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Domain.OrderManagement.Events;

/// <summary>
/// Emir oluşturuldu event.
/// </summary>
public sealed record OrderCreatedEvent(
    Guid OrderId,
    Guid UserId,
    TradingPair Pair,
    OrderSide Side,
    OrderType Type,
    Quantity Quantity,
    Price? LimitPrice = null)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Emir tamamen doldu event.
/// </summary>
public sealed record OrderFilledEvent(
    Guid OrderId,
    Guid UserId,
    TradingPair Pair,
    OrderSide Side,
    Quantity FilledQuantity,
    Price AveragePrice,
    Money TotalFees)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Emir iptal edildi event.
/// </summary>
public sealed record OrderCancelledEvent(
    Guid OrderId,
    Guid UserId,
    string? Reason = null)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Emir reddedildi event.
/// </summary>
public sealed record OrderRejectedEvent(
    Guid OrderId,
    Guid UserId,
    string Reason)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Kısmi dolum event.
/// </summary>
public sealed record OrderPartiallyFilledEvent(
    Guid OrderId,
    Guid UserId,
    Quantity FilledQuantity,
    Quantity RemainingQuantity,
    Price ExecutionPrice)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}
