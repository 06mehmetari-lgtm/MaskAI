using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.PositionManagement.Aggregates;

/// <summary>
/// Position Aggregate Root - portföy pozisyonu.
/// 
/// DDD: Her pozisyon bir varlığın toplam tutumunu temsil eder.
/// </summary>
public sealed class PositionAggregate
{
    // Identity
    public Guid PositionId { get; private set; }
    public Guid UserId { get; private set; }
    public Currency Asset { get; private set; }

    // Quantities
    public AssetAmount TotalQuantity { get; private set; }
    public AssetAmount AvailableQuantity { get; private set; }
    public AssetAmount LockedQuantity { get; private set; }

    // Cost Basis
    public Money AverageCost { get; private set; }
    public Money TotalCost { get; private set; }

    // Current Value (updated by market data)
    public Money CurrentPrice { get; private set; }
    public Money MarketValue { get; private set; }

    // P&L
    public Money UnrealizedPnL { get; private set; }
    public Money RealizedPnL { get; private set; }
    public decimal UnrealizedPnLPercent { get; private set; }

    // Timestamps
    public DateTime OpenedAtUtc { get; private set; }
    public DateTime LastUpdatedUtc { get; private set; }

    // Domain Events
    private readonly List<object> _domainEvents = new();
    public IReadOnlyList<object> DomainEvents => _domainEvents.AsReadOnly();

    private PositionAggregate() { } // EF

    /// <summary>
    /// Yeni pozisyon oluştur.
    /// </summary>
    public static PositionAggregate Open(Guid userId, Currency asset, AssetAmount quantity, Money cost)
    {
        var position = new PositionAggregate
        {
            PositionId = Guid.NewGuid(),
            UserId = userId,
            Asset = asset,
            TotalQuantity = quantity,
            AvailableQuantity = quantity,
            LockedQuantity = AssetAmount.Zero(asset),
            AverageCost = Money.Of(cost.Amount / quantity.Value, cost.Currency),
            TotalCost = cost,
            CurrentPrice = Money.Zero(cost.Currency),
            MarketValue = Money.Zero(cost.Currency),
            UnrealizedPnL = Money.Zero(cost.Currency),
            RealizedPnL = Money.Zero(cost.Currency),
            OpenedAtUtc = DateTime.UtcNow,
            LastUpdatedUtc = DateTime.UtcNow
        };

        position._domainEvents.Add(new PositionOpenedEvent(position.PositionId, userId, asset, quantity, cost));
        return position;
    }

    /// <summary>
    /// Pozisyona ekleme yap (alım).
    /// </summary>
    public void AddToPosition(AssetAmount quantity, Money cost)
    {
        var newTotal = TotalQuantity + quantity;
        var newTotalCost = TotalCost + cost;

        TotalQuantity = newTotal;
        AvailableQuantity = AvailableQuantity + quantity;
        TotalCost = newTotalCost;
        AverageCost = Money.Of(newTotalCost.Amount / newTotal.Value, cost.Currency);
        LastUpdatedUtc = DateTime.UtcNow;

        RecalculatePnL();
    }

    /// <summary>
    /// Pozisyondan çıkış (satış).
    /// </summary>
    public void ReducePosition(AssetAmount quantity, Money saleProceeds)
    {
        if (quantity.Value > AvailableQuantity.Value)
            throw new InvalidOperationException("Insufficient available quantity");

        // FIFO veya average cost bazında realized P&L hesapla
        var costBasis = Money.Of(AverageCost.Amount * quantity.Value, AverageCost.Currency);
        var realizedGain = saleProceeds - costBasis;

        TotalQuantity = TotalQuantity - quantity;
        AvailableQuantity = AvailableQuantity - quantity;
        TotalCost = Money.Of(TotalCost.Amount - costBasis.Amount, TotalCost.Currency);
        RealizedPnL = RealizedPnL + realizedGain;
        LastUpdatedUtc = DateTime.UtcNow;

        RecalculatePnL();

        _domainEvents.Add(new PositionReducedEvent(PositionId, UserId, quantity, realizedGain));
    }

    /// <summary>
    /// Miktar kilitle (açık emirler için).
    /// </summary>
    public void LockQuantity(AssetAmount quantity)
    {
        if (quantity.Value > AvailableQuantity.Value)
            throw new InvalidOperationException("Insufficient available quantity to lock");

        AvailableQuantity = AvailableQuantity - quantity;
        LockedQuantity = LockedQuantity + quantity;
        LastUpdatedUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Kilidi kaldır.
    /// </summary>
    public void UnlockQuantity(AssetAmount quantity)
    {
        if (quantity.Value > LockedQuantity.Value)
            throw new InvalidOperationException("Cannot unlock more than locked");

        LockedQuantity = LockedQuantity - quantity;
        AvailableQuantity = AvailableQuantity + quantity;
        LastUpdatedUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Piyasa fiyatını güncelle (P&L hesaplaması için).
    /// </summary>
    public void UpdateMarketPrice(Money newPrice)
    {
        CurrentPrice = newPrice;
        RecalculatePnL();
        LastUpdatedUtc = DateTime.UtcNow;
    }

    private void RecalculatePnL()
    {
        if (TotalQuantity.Value <= 0 || CurrentPrice.Amount <= 0) return;

        MarketValue = Money.Of(CurrentPrice.Amount * TotalQuantity.Value, CurrentPrice.Currency);
        UnrealizedPnL = MarketValue - TotalCost;
        UnrealizedPnLPercent = TotalCost.Amount > 0
            ? (UnrealizedPnL.Amount / TotalCost.Amount) * 100
            : 0;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Events
public sealed record PositionOpenedEvent(Guid PositionId, Guid UserId, Currency Asset, AssetAmount Quantity, Money Cost)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

public sealed record PositionReducedEvent(Guid PositionId, Guid UserId, AssetAmount Quantity, Money RealizedPnL)
{
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}
