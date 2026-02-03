using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;
using MaskAL.Domain.Trading.Domain.OrderManagement.Events;

namespace MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;

/// <summary>
/// Order Aggregate Root - emir yönetimi.
/// 
/// DDD: Aggregate Root, domain logic burada.
/// Clean Architecture: Infrastructure'dan bağımsız.
/// </summary>
public sealed class OrderAggregate
{
    // Identity
    public Guid OrderId { get; private set; }
    public string? ExchangeOrderId { get; private set; }

    // User & Exchange
    public Guid UserId { get; private set; }
    public ExchangeId Exchange { get; private set; }

    // Order Details
    public TradingPair Pair { get; private set; }
    public OrderType Type { get; private set; }
    public OrderSide Side { get; private set; }
    public OrderStatus Status { get; private set; }
    public TimeInForce TimeInForce { get; private set; }

    // Quantities & Prices
    public Quantity RequestedQuantity { get; private set; }
    public Quantity FilledQuantity { get; private set; }
    public Price? LimitPrice { get; private set; }
    public Price? StopPrice { get; private set; }
    public Price? AverageFilledPrice { get; private set; }

    // Fees
    public Money TotalFees { get; private set; }

    // Timestamps
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public DateTime? FilledAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }

    // Fills
    private readonly List<OrderFill> _fills = new();
    public IReadOnlyList<OrderFill> Fills => _fills.AsReadOnly();

    // Domain Events
    private readonly List<object> _domainEvents = new();
    public IReadOnlyList<object> DomainEvents => _domainEvents.AsReadOnly();

    private OrderAggregate() { } // EF

    /// <summary>
    /// Market emri oluştur.
    /// </summary>
    public static OrderAggregate CreateMarketOrder(
        Guid userId,
        ExchangeId exchange,
        TradingPair pair,
        OrderSide side,
        Quantity quantity)
    {
        var order = new OrderAggregate
        {
            OrderId = Guid.NewGuid(),
            UserId = userId,
            Exchange = exchange,
            Pair = pair,
            Type = OrderType.Market,
            Side = side,
            Status = OrderStatus.Created,
            TimeInForce = TimeInForce.IOC,
            RequestedQuantity = quantity,
            FilledQuantity = Quantity.Zero(pair.Base),
            TotalFees = Money.Zero(pair.Quote),
            CreatedAtUtc = DateTime.UtcNow
        };

        order.AddDomainEvent(new OrderCreatedEvent(order.OrderId, userId, pair, side, OrderType.Market, quantity));
        return order;
    }

    /// <summary>
    /// Limit emri oluştur.
    /// </summary>
    public static OrderAggregate CreateLimitOrder(
        Guid userId,
        ExchangeId exchange,
        TradingPair pair,
        OrderSide side,
        Quantity quantity,
        Price limitPrice,
        TimeInForce timeInForce = TimeInForce.GTC)
    {
        var order = new OrderAggregate
        {
            OrderId = Guid.NewGuid(),
            UserId = userId,
            Exchange = exchange,
            Pair = pair,
            Type = OrderType.Limit,
            Side = side,
            Status = OrderStatus.Created,
            TimeInForce = timeInForce,
            RequestedQuantity = quantity,
            FilledQuantity = Quantity.Zero(pair.Base),
            LimitPrice = limitPrice,
            TotalFees = Money.Zero(pair.Quote),
            CreatedAtUtc = DateTime.UtcNow
        };

        order.AddDomainEvent(new OrderCreatedEvent(order.OrderId, userId, pair, side, OrderType.Limit, quantity, limitPrice));
        return order;
    }

    /// <summary>
    /// Emri borsaya gönderildi olarak işaretle.
    /// </summary>
    public void MarkAsSubmitted(string exchangeOrderId)
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException($"Cannot submit order in status {Status}");

        ExchangeOrderId = exchangeOrderId;
        Status = OrderStatus.Pending;
        SubmittedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Borsa tarafından kabul edildi.
    /// </summary>
    public void MarkAsAccepted()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot accept order in status {Status}");

        Status = OrderStatus.Open;
    }

    /// <summary>
    /// Emir dolumu kaydet.
    /// </summary>
    public void RecordFill(Quantity filledQuantity, Price executionPrice, Money fee, string? exchangeTradeId = null)
    {
        if (Status is not (OrderStatus.Open or OrderStatus.PartiallyFilled or OrderStatus.Pending))
            throw new InvalidOperationException($"Cannot fill order in status {Status}");

        var fill = new OrderFill(OrderId, filledQuantity, executionPrice, fee, exchangeTradeId);
        _fills.Add(fill);

        FilledQuantity += filledQuantity;
        TotalFees += fee;

        // Average price hesapla
        var totalValue = _fills.Sum(f => f.ExecutionPrice.Value * f.FilledQuantity.Value);
        var totalQty = _fills.Sum(f => f.FilledQuantity.Value);
        AverageFilledPrice = Price.Of(totalValue / totalQty, Pair);

        // Status güncelle
        Status = FilledQuantity >= RequestedQuantity ? OrderStatus.Filled : OrderStatus.PartiallyFilled;

        if (Status == OrderStatus.Filled)
        {
            FilledAtUtc = DateTime.UtcNow;
            AddDomainEvent(new OrderFilledEvent(OrderId, UserId, Pair, Side, FilledQuantity, AverageFilledPrice.Value, TotalFees));
        }
    }

    /// <summary>
    /// Emri iptal et.
    /// </summary>
    public void Cancel(string? reason = null)
    {
        if (Status is OrderStatus.Filled or OrderStatus.Cancelled or OrderStatus.Rejected)
            throw new InvalidOperationException($"Cannot cancel order in status {Status}");

        Status = OrderStatus.Cancelled;
        CancelledAtUtc = DateTime.UtcNow;

        AddDomainEvent(new OrderCancelledEvent(OrderId, UserId, reason));
    }

    /// <summary>
    /// Borsa tarafından reddedildi.
    /// </summary>
    public void Reject(string reason)
    {
        if (Status is OrderStatus.Filled or OrderStatus.Cancelled)
            throw new InvalidOperationException($"Cannot reject order in status {Status}");

        Status = OrderStatus.Rejected;
        AddDomainEvent(new OrderRejectedEvent(OrderId, UserId, reason));
    }

    /// <summary>
    /// Kalan miktar.
    /// </summary>
    public Quantity RemainingQuantity => RequestedQuantity - FilledQuantity;

    /// <summary>
    /// Dolum yüzdesi.
    /// </summary>
    public decimal FillPercentage => RequestedQuantity.Value > 0
        ? (FilledQuantity.Value / RequestedQuantity.Value) * 100
        : 0;

    private void AddDomainEvent(object @event) => _domainEvents.Add(@event);
    public void ClearDomainEvents() => _domainEvents.Clear();
}
