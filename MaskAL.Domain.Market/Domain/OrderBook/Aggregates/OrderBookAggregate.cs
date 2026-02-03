using System.Collections.Generic;
using System.Linq;
using MaskAL.Domain.Market.Domain.OrderBook.Entities;
using MaskAL.Domain.Market.Domain.OrderBook.Events;

namespace MaskAL.Domain.Market.Domain.OrderBook.Aggregates;

/// <summary>
/// Bir işlem çiftinin emir defterini yöneten Aggregate Root.
/// </summary>
public class OrderBookAggregate
{
    public string Symbol { get; private set; }

    // Alışlar: Fiyata göre büyükten küçüğe sıralı (En iyi alıcı en üstte)
    private readonly SortedDictionary<decimal, OrderBookEntry> _bids = new(Comparer<decimal>.Create((a, b) => b.CompareTo(a)));

    // Satışlar: Fiyata göre küçükten büyüğe sıralı (En iyi satıcı en üstte)
    private readonly SortedDictionary<decimal, OrderBookEntry> _asks = new();

    public OrderBookAggregate(string symbol)
    {
        Symbol = symbol;
    }

    /// <summary>
    /// Deftere yeni bir seviye ekler veya mevcut seviyeyi günceller.
    /// </summary>
    public void ApplyUpdate(string side, decimal price, decimal amount)
    {
        var targetMap = side.ToUpper() == "BUY" ? _bids : _asks;

        if (amount == 0)
        {
            targetMap.Remove(price);
        }
        else
        {
            if (targetMap.TryGetValue(price, out var entry))
            {
                entry.UpdateAmount(amount);
            }
            else
            {
                targetMap.Add(price, new OrderBookEntry(price, amount));
            }
        }
    }

    /// <summary>
    /// Anlık defter durumunu bir Event olarak döner.
    /// </summary>
    public OrderBookUpdatedEvent CreateSnapshotEvent()
    {
        return new OrderBookUpdatedEvent
        {
            Symbol = this.Symbol,
            Bids = _bids.Values.Take(20).ToList(), // Sadece en iyi 20 seviye
            Asks = _asks.Values.Take(20).ToList()
        };
    }

    // Spread: En iyi alış ve satış arasındaki fark
    public decimal GetSpread()
    {
        if (!_bids.Any() || !_asks.Any()) return 0;
        return _asks.Keys.First() - _bids.Keys.First();
    }
}