using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters;

public class MockExchangeAdapter : IExchangeAdapter
{
    public ExchangeId ExchangeId => ExchangeId.BinanceTR;
    public bool SupportsTRY => true;
    public IReadOnlyList<TradingPair> SupportedPairs { get; } = new[]
    {
        TradingPair.BTC_TRY, TradingPair.ETH_TRY, TradingPair.USDT_TRY, TradingPair.BTC_USDT
    };

    public Task<bool> IsConnectedAsync(CancellationToken ct = default) => Task.FromResult(true);
    public Task ConnectAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task DisconnectAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task<SubmitOrderResult> SubmitOrderAsync(OrderAggregate order, CancellationToken ct = default)
    {
        // Simulate successful order submission
        return Task.FromResult(new SubmitOrderResult(true, $"MOCK-{Guid.NewGuid()}", null, null));
    }

    public Task<CancelOrderResult> CancelOrderAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        return Task.FromResult(new CancelOrderResult(true, null, null));
    }

    public Task<ExchangeOrderStatus> GetOrderStatusAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        return Task.FromResult(new ExchangeOrderStatus
        {
            ExchangeOrderId = exchangeOrderId,
            Status = OrderStatus.Filled,
            UpdatedAtUtc = DateTime.UtcNow
        });
    }

    public Task<TickerData> GetTickerAsync(TradingPair pair, CancellationToken ct = default)
    {
        return Task.FromResult(new TickerData
        {
            Pair = pair,
            LastPrice = Price.Of(95000, pair),
            BidPrice = Price.Of(94990, pair),
            AskPrice = Price.Of(95010, pair),
            TimestampUtc = DateTime.UtcNow
        });
    }

    public Task<OrderBookData> GetOrderBookAsync(TradingPair pair, int depth = 20, CancellationToken ct = default)
    {
        return Task.FromResult(new OrderBookData { Pair = pair, TimestampUtc = DateTime.UtcNow });
    }

    public Task<AccountBalance> GetBalanceAsync(Currency currency, CancellationToken ct = default)
    {
        return Task.FromResult(new AccountBalance { Currency = currency, Available = 100000, Locked = 0 });
    }

    public Task<IReadOnlyList<AccountBalance>> GetAllBalancesAsync(CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<AccountBalance>>(new[]
        {
            new AccountBalance { Currency = Currency.USDT, Available = 50000, Locked = 0 },
            new AccountBalance { Currency = Currency.BTC, Available = 1.5m, Locked = 0.1m }
        });
    }
}
