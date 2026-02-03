using MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters;

namespace MaskAL.Domain.Trading.Application.CancelOrder;

/// <summary>
/// Cancel Order Use Case.
/// </summary>
public sealed class CancelOrderUseCase
{
    private readonly IExchangeAdapter _exchangeAdapter;

    public CancelOrderUseCase(IExchangeAdapter exchangeAdapter)
    {
        _exchangeAdapter = exchangeAdapter;
    }

    public async Task<CancelOrderResult> ExecuteAsync(CancelOrderCommand command, CancellationToken ct = default)
    {
        var result = await _exchangeAdapter.CancelOrderAsync(command.ExchangeOrderId, ct);

        return result.Success
            ? CancelOrderResult.Success()
            : CancelOrderResult.Failed(result.ErrorCode!, result.ErrorMessage!);
    }
}

public sealed record CancelOrderCommand(Guid OrderId, string ExchangeOrderId);

public sealed record CancelOrderResult
{
    public bool IsSuccess { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static CancelOrderResult Success() => new() { IsSuccess = true };
    public static CancelOrderResult Failed(string code, string message) => new()
    {
        IsSuccess = false,
        ErrorCode = code,
        ErrorMessage = message
    };
}
