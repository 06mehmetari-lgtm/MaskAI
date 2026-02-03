using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;

namespace MaskAL.Domain.Trading.Domain.RiskChecks.Policies;

/// <summary>
/// Risk policy interface.
/// </summary>
public interface IRiskPolicy
{
    string PolicyName { get; }
    Task<PolicyCheckResult> CheckAsync(OrderAggregate order, RiskContext context, CancellationToken ct = default);
}

public sealed record PolicyCheckResult(bool IsPassed, string? ViolationCode = null, string? ViolationMessage = null);

public sealed record RiskContext
{
    public Guid UserId { get; init; }
    public Money AvailableBalance { get; init; }
    public Money DailyTradingVolume { get; init; }
    public int OpenOrderCount { get; init; }
    public Money MaxDailyLimit { get; init; }
    public Money MaxOrderSize { get; init; }
    public bool IsMarginEnabled { get; init; }
    public decimal MarginRatio { get; init; }
}

/// <summary>
/// Margin policy - teminat kontrolü.
/// </summary>
public sealed class MarginPolicy : IRiskPolicy
{
    private readonly decimal _minimumMarginRatio;

    public string PolicyName => "MarginCheck";

    public MarginPolicy(decimal minimumMarginRatio = 0.25m)
    {
        _minimumMarginRatio = minimumMarginRatio;
    }

    public Task<PolicyCheckResult> CheckAsync(OrderAggregate order, RiskContext context, CancellationToken ct = default)
    {
        if (!context.IsMarginEnabled)
            return Task.FromResult(new PolicyCheckResult(true));

        if (context.MarginRatio < _minimumMarginRatio)
        {
            return Task.FromResult(new PolicyCheckResult(
                false,
                "MARGIN_INSUFFICIENT",
                $"Margin ratio {context.MarginRatio:P} is below minimum {_minimumMarginRatio:P}"));
        }

        return Task.FromResult(new PolicyCheckResult(true));
    }
}

/// <summary>
/// Günlük limit kontrolü.
/// </summary>
public sealed class DailyLimitPolicy : IRiskPolicy
{
    public string PolicyName => "DailyLimitCheck";

    public Task<PolicyCheckResult> CheckAsync(OrderAggregate order, RiskContext context, CancellationToken ct = default)
    {
        var orderValue = order.LimitPrice?.CalculateTotal(order.RequestedQuantity)
                        ?? Money.Zero(order.Pair.Quote);

        var projectedVolume = context.DailyTradingVolume + orderValue;

        if (projectedVolume > context.MaxDailyLimit)
        {
            return Task.FromResult(new PolicyCheckResult(
                false,
                "DAILY_LIMIT_EXCEEDED",
                $"Daily limit {context.MaxDailyLimit} would be exceeded"));
        }

        return Task.FromResult(new PolicyCheckResult(true));
    }
}

/// <summary>
/// Bakiye kontrolü.
/// </summary>
public sealed class BalancePolicy : IRiskPolicy
{
    public string PolicyName => "BalanceCheck";

    public Task<PolicyCheckResult> CheckAsync(OrderAggregate order, RiskContext context, CancellationToken ct = default)
    {
        var orderValue = order.LimitPrice?.CalculateTotal(order.RequestedQuantity)
                        ?? Money.Zero(order.Pair.Quote);

        if (orderValue > context.AvailableBalance)
        {
            return Task.FromResult(new PolicyCheckResult(
                false,
                "INSUFFICIENT_BALANCE",
                $"Insufficient balance: {context.AvailableBalance}, required: {orderValue}"));
        }

        return Task.FromResult(new PolicyCheckResult(true));
    }
}

/// <summary>
/// Max emir büyüklüğü kontrolü.
/// </summary>
public sealed class MaxOrderSizePolicy : IRiskPolicy
{
    public string PolicyName => "MaxOrderSizeCheck";

    public Task<PolicyCheckResult> CheckAsync(OrderAggregate order, RiskContext context, CancellationToken ct = default)
    {
        var orderValue = order.LimitPrice?.CalculateTotal(order.RequestedQuantity)
                        ?? Money.Zero(order.Pair.Quote);

        if (orderValue > context.MaxOrderSize)
        {
            return Task.FromResult(new PolicyCheckResult(
                false,
                "ORDER_TOO_LARGE",
                $"Order size {orderValue} exceeds max {context.MaxOrderSize}"));
        }

        return Task.FromResult(new PolicyCheckResult(true));
    }
}
