using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAL.Domain.Trading.Infrastructure.ExchangeAdapters;

/// <summary>
/// Exchange adapter interface - tüm borsalar için tek arayüz.
/// 
/// Strategy Pattern: Her borsa kendi adapter'ını implement eder.
/// </summary>
public interface IExchangeAdapter
{
    ExchangeId ExchangeId { get; }
    bool SupportsTRY { get; }
    IReadOnlyList<TradingPair> SupportedPairs { get; }

    // Connection
    Task<bool> IsConnectedAsync(CancellationToken ct = default);
    Task ConnectAsync(CancellationToken ct = default);
    Task DisconnectAsync(CancellationToken ct = default);

    // Order Operations
    Task<SubmitOrderResult> SubmitOrderAsync(OrderAggregate order, CancellationToken ct = default);
    Task<CancelOrderResult> CancelOrderAsync(string exchangeOrderId, CancellationToken ct = default);
    Task<ExchangeOrderStatus> GetOrderStatusAsync(string exchangeOrderId, CancellationToken ct = default);

    // Market Data
    Task<TickerData> GetTickerAsync(TradingPair pair, CancellationToken ct = default);
    Task<OrderBookData> GetOrderBookAsync(TradingPair pair, int depth = 20, CancellationToken ct = default);

    // Account
    Task<AccountBalance> GetBalanceAsync(Currency currency, CancellationToken ct = default);
    Task<IReadOnlyList<AccountBalance>> GetAllBalancesAsync(CancellationToken ct = default);
}

// Result types
public sealed record SubmitOrderResult(bool Success, string? ExchangeOrderId, string? ErrorCode, string? ErrorMessage);
public sealed record CancelOrderResult(bool Success, string? ErrorCode, string? ErrorMessage);

public sealed record ExchangeOrderStatus
{
    public string ExchangeOrderId { get; init; } = string.Empty;
    public OrderStatus Status { get; init; }
    public Quantity FilledQuantity { get; init; }
    public Quantity RemainingQuantity { get; init; }
    public Price? AveragePrice { get; init; }
    public Money Fees { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}

public sealed record TickerData
{
    public TradingPair Pair { get; init; }
    public Price LastPrice { get; init; }
    public Price BidPrice { get; init; }
    public Price AskPrice { get; init; }
    public decimal Volume24h { get; init; }
    public decimal PriceChange24h { get; init; }
    public decimal PriceChangePercent24h { get; init; }
    public DateTime TimestampUtc { get; init; }
}

public sealed record OrderBookData
{
    public TradingPair Pair { get; init; }
    public IReadOnlyList<OrderBookLevel> Bids { get; init; } = Array.Empty<OrderBookLevel>();
    public IReadOnlyList<OrderBookLevel> Asks { get; init; } = Array.Empty<OrderBookLevel>();
    public DateTime TimestampUtc { get; init; }
}

public sealed record OrderBookLevel(Price Price, Quantity Quantity);

public sealed record AccountBalance
{
    public Currency Currency { get; init; }
    public decimal Available { get; init; }
    public decimal Locked { get; init; }
    public decimal Total => Available + Locked;
}
