namespace MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

/// <summary>
/// Para birimi - TRY varsayılan.
/// </summary>
public enum Currency
{
    // Fiat
    TRY = 0, USD = 1, EUR = 2, GBP = 3,

    // Stablecoin
    USDT = 10, USDC = 11, BUSD = 12,

    // Crypto
    BTC = 100, ETH = 101, BNB = 102, XRP = 103, SOL = 104, AVAX = 105, DOGE = 106, ADA = 107
}

public static class CurrencyExtensions
{
    public static bool IsFiat(this Currency c) => c is Currency.TRY or Currency.USD or Currency.EUR or Currency.GBP;
    public static bool IsStablecoin(this Currency c) => c is Currency.USDT or Currency.USDC or Currency.BUSD;
    public static bool IsCrypto(this Currency c) => (int)c >= 100 || c.IsStablecoin();
    public static int GetDecimalPlaces(this Currency c) => c switch
    {
        Currency.TRY or Currency.USD or Currency.EUR or Currency.GBP => 2,
        Currency.USDT or Currency.USDC or Currency.BUSD => 2,
        Currency.BTC => 8,
        _ => 6
    };
    public static string GetSymbol(this Currency c) => c switch
    {
        Currency.TRY => "₺",
        Currency.USD => "$",
        Currency.EUR => "€",
        Currency.GBP => "£",
        _ => c.ToString()
    };
}

/// <summary>
/// Para miktarı - aritmetik operasyonlar destekli.
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    public decimal Amount { get; }
    public Currency Currency { get; }

    public Money(decimal amount, Currency currency)
    {
        Amount = Math.Round(amount, currency.GetDecimalPlaces());
        Currency = currency;
    }

    public static Money Zero(Currency currency) => new(0, currency);
    public static Money Of(decimal amount, Currency currency) => new(amount, currency);

    public static Money operator +(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return new Money(a.Amount + b.Amount, a.Currency);
    }

    public static Money operator -(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return new Money(a.Amount - b.Amount, a.Currency);
    }

    public static Money operator *(Money a, decimal multiplier) => new(a.Amount * multiplier, a.Currency);
    public static Money operator /(Money a, decimal divisor) => new(a.Amount / divisor, a.Currency);

    public static bool operator >(Money a, Money b) { EnsureSameCurrency(a, b); return a.Amount > b.Amount; }
    public static bool operator <(Money a, Money b) { EnsureSameCurrency(a, b); return a.Amount < b.Amount; }
    public static bool operator >=(Money a, Money b) => !(a < b);
    public static bool operator <=(Money a, Money b) => !(a > b);

    public int CompareTo(Money other) { EnsureSameCurrency(this, other); return Amount.CompareTo(other.Amount); }

    public Money Abs() => new(Math.Abs(Amount), Currency);
    public bool IsPositive => Amount > 0;
    public bool IsNegative => Amount < 0;
    public bool IsZero => Amount == 0;

    private static void EnsureSameCurrency(Money a, Money b)
    {
        if (a.Currency != b.Currency) throw new InvalidOperationException($"Currency mismatch: {a.Currency} vs {b.Currency}");
    }

    public override string ToString() => $"{Currency.GetSymbol()}{Amount:N2}";
}

/// <summary>
/// Varlık miktarı (crypto için).
/// </summary>
public readonly record struct AssetAmount
{
    public decimal Value { get; }
    public Currency Asset { get; }

    public AssetAmount(decimal value, Currency asset)
    {
        if (value < 0) throw new ArgumentException("Amount cannot be negative", nameof(value));
        Value = Math.Round(value, asset.GetDecimalPlaces());
        Asset = asset;
    }

    public static AssetAmount Of(decimal value, Currency asset) => new(value, asset);
    public static AssetAmount Zero(Currency asset) => new(0, asset);

    public static AssetAmount operator +(AssetAmount a, AssetAmount b)
    {
        if (a.Asset != b.Asset) throw new InvalidOperationException("Asset mismatch");
        return new AssetAmount(a.Value + b.Value, a.Asset);
    }

    public static AssetAmount operator -(AssetAmount a, AssetAmount b)
    {
        if (a.Asset != b.Asset) throw new InvalidOperationException("Asset mismatch");
        return new AssetAmount(a.Value - b.Value, a.Asset);
    }

    public override string ToString() => $"{Value} {Asset}";
}
