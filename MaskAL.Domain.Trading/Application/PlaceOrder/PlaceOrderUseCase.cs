using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;
using MaskAL.Domain.Trading.Domain.RiskChecks.Policies;
using MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters;

namespace MaskAL.Domain.Trading.Application.PlaceOrder;

/// <summary>
/// Place Order Use Case - emir verme.
/// </summary>
public sealed class PlaceOrderUseCase
{
    private readonly IEnumerable<IRiskPolicy> _riskPolicies;
    private readonly IExchangeAdapter _exchangeAdapter;

    public PlaceOrderUseCase(IEnumerable<IRiskPolicy> riskPolicies, IExchangeAdapter exchangeAdapter)
    {
        _riskPolicies = riskPolicies;
        _exchangeAdapter = exchangeAdapter;
    }

    public async Task<PlaceOrderResult> ExecuteAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        // 1. Create order
        var order = command.OrderType == OrderType.Market
            ? OrderAggregate.CreateMarketOrder(command.UserId, command.Exchange, command.Pair, command.Side, command.Quantity)
            : OrderAggregate.CreateLimitOrder(command.UserId, command.Exchange, command.Pair, command.Side, command.Quantity, command.LimitPrice!.Value);

        // 2. Run risk checks
        var riskContext = new RiskContext
        {
            UserId = command.UserId,
            AvailableBalance = command.AvailableBalance,
            DailyTradingVolume = command.DailyTradingVolume,
            MaxDailyLimit = command.MaxDailyLimit,
            MaxOrderSize = command.MaxOrderSize,
            IsMarginEnabled = command.IsMarginEnabled,
            MarginRatio = command.MarginRatio
        };

        foreach (var policy in _riskPolicies)
        {
            var result = await policy.CheckAsync(order, riskContext, ct);
            if (!result.IsPassed)
            {
                return PlaceOrderResult.Rejected(result.ViolationCode!, result.ViolationMessage!);
            }
        }

        // 3. Submit to exchange
        var submitResult = await _exchangeAdapter.SubmitOrderAsync(order, ct);
        if (!submitResult.Success)
        {
            return PlaceOrderResult.Failed(submitResult.ErrorCode!, submitResult.ErrorMessage!);
        }

        order.MarkAsSubmitted(submitResult.ExchangeOrderId!);
        order.MarkAsAccepted();

        return PlaceOrderResult.Success(order.OrderId, submitResult.ExchangeOrderId!);
    }
}

public sealed record PlaceOrderCommand
{
    public Guid UserId { get; init; }
    public ExchangeId Exchange { get; init; }
    public TradingPair Pair { get; init; }
    public OrderType OrderType { get; init; }
    public OrderSide Side { get; init; }
    public Quantity Quantity { get; init; }
    public Price? LimitPrice { get; init; }

    // Risk context
    public Money AvailableBalance { get; init; }
    public Money DailyTradingVolume { get; init; }
    public Money MaxDailyLimit { get; init; }
    public Money MaxOrderSize { get; init; }
    public bool IsMarginEnabled { get; init; }
    public decimal MarginRatio { get; init; }
}

public sealed record PlaceOrderResult
{
    public bool IsSuccess { get; init; }
    public Guid? OrderId { get; init; }
    public string? ExchangeOrderId { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static PlaceOrderResult Success(Guid orderId, string exchangeOrderId) => new()
    {
        IsSuccess = true,
        OrderId = orderId,
        ExchangeOrderId = exchangeOrderId
    };

    public static PlaceOrderResult Rejected(string code, string message) => new()
    {
        IsSuccess = false,
        ErrorCode = code,
        ErrorMessage = message
    };

    public static PlaceOrderResult Failed(string code, string message) => new()
    {
        IsSuccess = false,
        ErrorCode = code,
        ErrorMessage = message
    };
}
