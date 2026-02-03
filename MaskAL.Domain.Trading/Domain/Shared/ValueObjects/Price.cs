namespace MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

/// <summary>
/// Fiyat - trading pair ile birlikte.
/// </summary>
public readonly record struct Price : IComparable<Price>
{
    public decimal Value { get; }
    public TradingPair Pair { get; }

    public Price(decimal value, TradingPair pair)
    {
        if (value < 0) throw new ArgumentException("Price cannot be negative", nameof(value));
        Value = Math.Round(value, pair.Quote.GetDecimalPlaces());
        Pair = pair;
    }

    public static Price Of(decimal value, TradingPair pair) => new(value, pair);

    /// <summary>
    /// Toplam değer hesapla.
    /// </summary>
    public Money CalculateTotal(Quantity quantity)
    {
        if (quantity.Asset != Pair.Base)
            throw new InvalidOperationException($"Quantity asset {quantity.Asset} does not match pair base {Pair.Base}");

        return new Money(Value * quantity.Value, Pair.Quote);
    }

    /// <summary>
    /// Miktar hesapla (para birimi / fiyat).
    /// </summary>
    public Quantity CalculateQuantity(Money money)
    {
        if (money.Currency != Pair.Quote)
            throw new InvalidOperationException($"Money currency {money.Currency} does not match pair quote {Pair.Quote}");

        if (Value == 0) throw new DivideByZeroException("Cannot calculate quantity at zero price");

        return new Quantity(money.Amount / Value, Pair.Base);
    }

    public static bool operator >(Price left, Price right)
    {
        EnsureSamePair(left, right);
        return left.Value > right.Value;
    }

    public static bool operator <(Price left, Price right)
    {
        EnsureSamePair(left, right);
        return left.Value < right.Value;
    }

    public static bool operator >=(Price left, Price right) => !(left < right);
    public static bool operator <=(Price left, Price right) => !(left > right);

    public int CompareTo(Price other)
    {
        EnsureSamePair(this, other);
        return Value.CompareTo(other.Value);
    }

    /// <summary>
    /// Fiyat farkı yüzdesi.
    /// </summary>
    public decimal PercentageDifference(Price other)
    {
        EnsureSamePair(this, other);
        if (Value == 0) return 0;
        return ((other.Value - Value) / Value) * 100;
    }

    private static void EnsureSamePair(Price left, Price right)
    {
        if (left.Pair != right.Pair)
            throw new InvalidOperationException($"Cannot compare prices of different pairs: {left.Pair} vs {right.Pair}");
    }

    public override string ToString() => $"{Value} {Pair}";
}
