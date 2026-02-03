using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Domain.ExecutionEngine.Services;

/// <summary>
/// Execution service interface - emir yürütme.
/// </summary>
public interface IExecutionService
{
    Task<ExecutionResult> ExecuteOrderAsync(OrderAggregate order, CancellationToken ct = default);
    Task<ExecutionResult> CancelOrderAsync(OrderAggregate order, CancellationToken ct = default);
    Task<OrderStatusResult> GetOrderStatusAsync(Guid orderId, ExchangeId exchange, CancellationToken ct = default);
}

/// <summary>
/// Execution result.
/// </summary>
public sealed record ExecutionResult
{
    public bool IsSuccess { get; init; }
    public string? ExchangeOrderId { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public ExecutionStatus Status { get; init; }
    public DateTime ExecutedAtUtc { get; init; } = DateTime.UtcNow;

    public static ExecutionResult Success(string exchangeOrderId) => new()
    {
        IsSuccess = true,
        ExchangeOrderId = exchangeOrderId,
        Status = ExecutionStatus.Submitted
    };

    public static ExecutionResult Failure(string errorCode, string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage,
        Status = ExecutionStatus.Failed
    };
}

public sealed record OrderStatusResult
{
    public Guid OrderId { get; init; }
    public string? ExchangeOrderId { get; init; }
    public OrderStatus Status { get; init; }
    public Quantity FilledQuantity { get; init; }
    public Price? AveragePrice { get; init; }
}

public enum ExecutionStatus
{
    Submitted = 0,
    Accepted = 1,
    PartiallyFilled = 2,
    Filled = 3,
    Cancelled = 4,
    Failed = 5
}
