using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

/// <summary>
/// Emir dolum kaydı - partial fill tracking.
/// </summary>
public sealed class OrderFill
{
    public Guid FillId { get; private set; }
    public Guid OrderId { get; private set; }
    public DateTime FilledAtUtc { get; private set; }
    public Quantity FilledQuantity { get; private set; }
    public Price ExecutionPrice { get; private set; }
    public Money Fee { get; private set; }
    public string? ExchangeTradeId { get; private set; }

    private OrderFill() { } // EF

    public OrderFill(
        Guid orderId,
        Quantity filledQuantity,
        Price executionPrice,
        Money fee,
        string? exchangeTradeId = null)
    {
        FillId = Guid.NewGuid();
        OrderId = orderId;
        FilledAtUtc = DateTime.UtcNow;
        FilledQuantity = filledQuantity;
        ExecutionPrice = executionPrice;
        Fee = fee;
        ExchangeTradeId = exchangeTradeId;
    }

    /// <summary>
    /// Net dolum değeri (fee çıkarılmış).
    /// </summary>
    public Money NetValue => ExecutionPrice.CalculateTotal(FilledQuantity) - Fee;

    /// <summary>
    /// Brüt dolum değeri.
    /// </summary>
    public Money GrossValue => ExecutionPrice.CalculateTotal(FilledQuantity);
}
