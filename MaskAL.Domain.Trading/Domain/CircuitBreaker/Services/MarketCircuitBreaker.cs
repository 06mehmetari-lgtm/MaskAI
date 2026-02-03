using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Trading.Domain.CircuitBreaker.Services;

/// <summary>
/// Market circuit breaker - aşırı volatilite durumunda trading durdurma.
/// 
/// Türkiye SPK regülasyonlarına uygun.
/// </summary>
public interface ICircuitBreaker
{
    CircuitBreakerStatus GetStatus(TradingPair pair, ExchangeId exchange);
    bool IsOpen(TradingPair pair, ExchangeId exchange);
    void Trip(TradingPair pair, ExchangeId exchange, string reason, TimeSpan duration);
    void Reset(TradingPair pair, ExchangeId exchange);
}

public sealed record CircuitBreakerStatus
{
    public TradingPair Pair { get; init; }
    public ExchangeId Exchange { get; init; }
    public CircuitBreakerState State { get; init; }
    public string? TripReason { get; init; }
    public DateTime? TrippedAtUtc { get; init; }
    public DateTime? ResetAtUtc { get; init; }
    public TimeSpan? CooldownRemaining { get; init; }
}

public enum CircuitBreakerState
{
    Closed = 0,     // Normal trading
    Open = 1,       // Trading halted
    HalfOpen = 2    // Test phase
}

/// <summary>
/// In-memory circuit breaker.
/// </summary>
public sealed class MarketCircuitBreaker : ICircuitBreaker
{
    private readonly Dictionary<string, CircuitBreakerEntry> _circuits = new();
    private readonly object _lock = new();

    public CircuitBreakerStatus GetStatus(TradingPair pair, ExchangeId exchange)
    {
        var key = GetKey(pair, exchange);
        lock (_lock)
        {
            if (_circuits.TryGetValue(key, out var entry))
            {
                // Auto-reset if cooldown expired
                if (entry.State == CircuitBreakerState.Open &&
                    entry.ResetAtUtc.HasValue &&
                    DateTime.UtcNow >= entry.ResetAtUtc)
                {
                    entry.State = CircuitBreakerState.Closed;
                }

                return new CircuitBreakerStatus
                {
                    Pair = pair,
                    Exchange = exchange,
                    State = entry.State,
                    TripReason = entry.TripReason,
                    TrippedAtUtc = entry.TrippedAtUtc,
                    ResetAtUtc = entry.ResetAtUtc,
                    CooldownRemaining = entry.ResetAtUtc > DateTime.UtcNow
                        ? entry.ResetAtUtc - DateTime.UtcNow
                        : null
                };
            }
        }

        return new CircuitBreakerStatus
        {
            Pair = pair,
            Exchange = exchange,
            State = CircuitBreakerState.Closed
        };
    }

    public bool IsOpen(TradingPair pair, ExchangeId exchange)
    {
        return GetStatus(pair, exchange).State == CircuitBreakerState.Open;
    }

    public void Trip(TradingPair pair, ExchangeId exchange, string reason, TimeSpan duration)
    {
        var key = GetKey(pair, exchange);
        lock (_lock)
        {
            _circuits[key] = new CircuitBreakerEntry
            {
                State = CircuitBreakerState.Open,
                TripReason = reason,
                TrippedAtUtc = DateTime.UtcNow,
                ResetAtUtc = DateTime.UtcNow + duration
            };
        }
    }

    public void Reset(TradingPair pair, ExchangeId exchange)
    {
        var key = GetKey(pair, exchange);
        lock (_lock)
        {
            if (_circuits.TryGetValue(key, out var entry))
            {
                entry.State = CircuitBreakerState.Closed;
                entry.TripReason = null;
            }
        }
    }

    private static string GetKey(TradingPair pair, ExchangeId exchange) => $"{exchange}:{pair}";

    private sealed class CircuitBreakerEntry
    {
        public CircuitBreakerState State { get; set; }
        public string? TripReason { get; set; }
        public DateTime? TrippedAtUtc { get; set; }
        public DateTime? ResetAtUtc { get; set; }
    }
}
