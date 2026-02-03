namespace MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

/// <summary>
/// Miktar - crypto için yüksek hassasiyet.
/// </summary>
public readonly record struct Quantity : IComparable<Quantity>
{
    public decimal Value { get; }
    public Currency Asset { get; }

    public Quantity(decimal value, Currency asset)
    {
        if (value < 0) throw new ArgumentException("Quantity cannot be negative", nameof(value));
        Value = Math.Round(value, asset.GetDecimalPlaces());
        Asset = asset;
    }

    public static Quantity Of(decimal value, Currency asset) => new(value, asset);
    public static Quantity Zero(Currency asset) => new(0, asset);

    public static Quantity operator +(Quantity left, Quantity right)
    {
        EnsureSameAsset(left, right);
        return new Quantity(left.Value + right.Value, left.Asset);
    }

    public static Quantity operator -(Quantity left, Quantity right)
    {
        EnsureSameAsset(left, right);
        var result = left.Value - right.Value;
        if (result < 0) throw new InvalidOperationException("Quantity cannot go negative");
        return new Quantity(result, left.Asset);
    }

    public static Quantity operator *(Quantity quantity, decimal multiplier) =>
        new(quantity.Value * multiplier, quantity.Asset);

    public static bool operator >(Quantity left, Quantity right)
    {
        EnsureSameAsset(left, right);
        return left.Value > right.Value;
    }

    public static bool operator <(Quantity left, Quantity right)
    {
        EnsureSameAsset(left, right);
        return left.Value < right.Value;
    }

    public static bool operator >=(Quantity left, Quantity right) => !(left < right);
    public static bool operator <=(Quantity left, Quantity right) => !(left > right);

    public int CompareTo(Quantity other)
    {
        EnsureSameAsset(this, other);
        return Value.CompareTo(other.Value);
    }

    public bool IsZero => Value == 0;

    private static void EnsureSameAsset(Quantity left, Quantity right)
    {
        if (left.Asset != right.Asset)
            throw new InvalidOperationException($"Cannot operate on different assets: {left.Asset} vs {right.Asset}");
    }

    public override string ToString() => $"{Value} {Asset}";
}
