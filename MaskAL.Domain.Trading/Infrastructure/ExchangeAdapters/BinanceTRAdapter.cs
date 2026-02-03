using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters;

/// <summary>
/// Binance TR adapter - Türkiye'nin en büyük crypto borsası.
/// </summary>
public sealed class BinanceTRAdapter : IExchangeAdapter
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _secretKey;
    private bool _isConnected;

    public ExchangeId ExchangeId => ExchangeId.BinanceTR;
    public bool SupportsTRY => true;

    public IReadOnlyList<TradingPair> SupportedPairs { get; } = new[]
    {
        TradingPair.BTC_TRY,
        TradingPair.ETH_TRY,
        TradingPair.BNB_TRY,
        TradingPair.USDT_TRY,
        TradingPair.SOL_TRY,
        TradingPair.XRP_TRY,
        TradingPair.AVAX_TRY,
        TradingPair.DOGE_TRY
    };

    public BinanceTRAdapter(HttpClient httpClient, string apiKey, string secretKey)
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _secretKey = secretKey;
    }

    public Task<bool> IsConnectedAsync(CancellationToken ct = default) => Task.FromResult(_isConnected);

    public Task ConnectAsync(CancellationToken ct = default)
    {
        _isConnected = true;
        return Task.CompletedTask;
    }

    public Task DisconnectAsync(CancellationToken ct = default)
    {
        _isConnected = false;
        return Task.CompletedTask;
    }

    public async Task<SubmitOrderResult> SubmitOrderAsync(OrderAggregate order, CancellationToken ct = default)
    {
        // TODO: Implement actual Binance TR API call
        await Task.Delay(100, ct);
        return new SubmitOrderResult(true, Guid.NewGuid().ToString("N"), null, null);
    }

    public async Task<CancelOrderResult> CancelOrderAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new CancelOrderResult(true, null, null);
    }

    public async Task<ExchangeOrderStatus> GetOrderStatusAsync(string exchangeOrderId, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new ExchangeOrderStatus
        {
            ExchangeOrderId = exchangeOrderId,
            Status = OrderStatus.Filled,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public async Task<TickerData> GetTickerAsync(TradingPair pair, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new TickerData
        {
            Pair = pair,
            LastPrice = Price.Of(2_850_000m, pair),
            BidPrice = Price.Of(2_849_000m, pair),
            AskPrice = Price.Of(2_851_000m, pair),
            Volume24h = 1500m,
            PriceChangePercent24h = 2.5m,
            TimestampUtc = DateTime.UtcNow
        };
    }

    public async Task<OrderBookData> GetOrderBookAsync(TradingPair pair, int depth = 20, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new OrderBookData
        {
            Pair = pair,
            Bids = Array.Empty<OrderBookLevel>(),
            Asks = Array.Empty<OrderBookLevel>(),
            TimestampUtc = DateTime.UtcNow
        };
    }

    public async Task<AccountBalance> GetBalanceAsync(Currency currency, CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new AccountBalance { Currency = currency, Available = 10000, Locked = 0 };
    }

    public async Task<IReadOnlyList<AccountBalance>> GetAllBalancesAsync(CancellationToken ct = default)
    {
        await Task.Delay(50, ct);
        return new[]
        {
            new AccountBalance { Currency = Currency.TRY, Available = 50000, Locked = 5000 },
            new AccountBalance { Currency = Currency.BTC, Available = 0.5m, Locked = 0 },
            new AccountBalance { Currency = Currency.USDT, Available = 1000, Locked = 0 }
        };
    }
}
