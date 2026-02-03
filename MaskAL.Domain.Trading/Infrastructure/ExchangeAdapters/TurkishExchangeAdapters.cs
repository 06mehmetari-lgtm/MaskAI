using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters;

/// <summary>
/// BTCTurk adapter - Türkiye'nin ilk crypto borsası.
/// </summary>
public sealed class BTCTurkAdapter : IExchangeAdapter
{
    private readonly HttpClient _httpClient;
    private readonly string _publicKey;
    private readonly string _privateKey;
    private bool _isConnected;

    public ExchangeId ExchangeId => ExchangeId.BTCTurk;
    public bool SupportsTRY => true;

    public IReadOnlyList<TradingPair> SupportedPairs { get; } = new[]
    {
        TradingPair.BTC_TRY,
        TradingPair.ETH_TRY,
        TradingPair.USDT_TRY,
        TradingPair.XRP_TRY,
        TradingPair.SOL_TRY
    };

    public BTCTurkAdapter(HttpClient httpClient, string publicKey, string privateKey)
    {
        _httpClient = httpClient;
        _publicKey = publicKey;
        _privateKey = privateKey;
    }

    public Task<bool> IsConnectedAsync(CancellationToken ct = default) => Task.FromResult(_isConnected);
    public Task ConnectAsync(CancellationToken ct = default) { _isConnected = true; return Task.CompletedTask; }
    public Task DisconnectAsync(CancellationToken ct = default) { _isConnected = false; return Task.CompletedTask; }

    public async Task<SubmitOrderResult> SubmitOrderAsync(OrderAggregate order, CancellationToken ct = default)
    {
        await Task.Delay(100, ct);
        return new SubmitOrderResult(true, $"BTCTURK_{Guid.NewGuid():N}", null, null);
    }

    public async Task<CancelOrderResult> CancelOrderAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new CancelOrderResult(true, null, null);
    }

    public async Task<ExchangeOrderStatus> GetOrderStatusAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new ExchangeOrderStatus { ExchangeOrderId = exchangeOrderId, Status = OrderStatus.Filled, UpdatedAtUtc = DateTime.UtcNow };
    }

    public async Task<TickerData> GetTickerAsync(TradingPair pair, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new TickerData { Pair = pair, LastPrice = Price.Of(2_848_000m, pair), TimestampUtc = DateTime.UtcNow };
    }

    public async Task<OrderBookData> GetOrderBookAsync(TradingPair pair, int depth = 20, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new OrderBookData { Pair = pair, TimestampUtc = DateTime.UtcNow };
    }

    public async Task<AccountBalance> GetBalanceAsync(Currency currency, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new AccountBalance { Currency = currency, Available = 10000 };
    }

    public async Task<IReadOnlyList<AccountBalance>> GetAllBalancesAsync(CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new[] { new AccountBalance { Currency = Currency.TRY, Available = 25000 } };
    }
}

/// <summary>
/// Paribu adapter - Türkiye'nin popüler crypto borsası.
/// </summary>
public sealed class ParibuAdapter : IExchangeAdapter
{
    private readonly HttpClient _httpClient;
    private bool _isConnected;

    public ExchangeId ExchangeId => ExchangeId.Paribu;
    public bool SupportsTRY => true;

    public IReadOnlyList<TradingPair> SupportedPairs { get; } = new[]
    {
        TradingPair.BTC_TRY,
        TradingPair.ETH_TRY,
        TradingPair.USDT_TRY
    };

    public ParibuAdapter(HttpClient httpClient) => _httpClient = httpClient;

    public Task<bool> IsConnectedAsync(CancellationToken ct = default) => Task.FromResult(_isConnected);
    public Task ConnectAsync(CancellationToken ct = default) { _isConnected = true; return Task.CompletedTask; }
    public Task DisconnectAsync(CancellationToken ct = default) { _isConnected = false; return Task.CompletedTask; }

    public async Task<SubmitOrderResult> SubmitOrderAsync(OrderAggregate order, CancellationToken ct = default)
    {
        await Task.Delay(100, ct);
        return new SubmitOrderResult(true, $"PARIBU_{Guid.NewGuid():N}", null, null);
    }

    public async Task<CancelOrderResult> CancelOrderAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new CancelOrderResult(true, null, null);
    }

    public async Task<ExchangeOrderStatus> GetOrderStatusAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new ExchangeOrderStatus { ExchangeOrderId = exchangeOrderId, Status = OrderStatus.Filled, UpdatedAtUtc = DateTime.UtcNow };
    }

    public async Task<TickerData> GetTickerAsync(TradingPair pair, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new TickerData { Pair = pair, LastPrice = Price.Of(2_847_500m, pair), TimestampUtc = DateTime.UtcNow };
    }

    public async Task<OrderBookData> GetOrderBookAsync(TradingPair pair, int depth = 20, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new OrderBookData { Pair = pair, TimestampUtc = DateTime.UtcNow };
    }

    public async Task<AccountBalance> GetBalanceAsync(Currency currency, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new AccountBalance { Currency = currency, Available = 10000 };
    }

    public async Task<IReadOnlyList<AccountBalance>> GetAllBalancesAsync(CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new[] { new AccountBalance { Currency = Currency.TRY, Available = 15000 } };
    }
}
