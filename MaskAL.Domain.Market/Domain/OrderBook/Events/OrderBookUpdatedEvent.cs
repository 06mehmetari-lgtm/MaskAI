using System;
using System.Collections.Generic;
using MaskAL.Domain.Market.Domain.OrderBook.Entities;

namespace MaskAL.Domain.Market.Domain.OrderBook.Events;

/// <summary>
/// Emir defteri değiştiğinde tetiklenen Domain Event.
/// </summary>
public record OrderBookUpdatedEvent
{
    public required string Symbol { get; init; }
    public required List<OrderBookEntry> Bids { get; init; } // Alış emirleri
    public required List<OrderBookEntry> Asks { get; init; } // Satış emirleri
    public DateTime UpdatedAt { get; init; } = DateTime.UtcNow;
}