namespace MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

/// <summary>
/// Para miktarı - immutable value object.
/// 
/// NEDEN: Financial domain'de para her zaman currency ile birlikte.
/// TRY varsayılan para birimi.
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    public decimal Amount { get; }
    public Currency Currency { get; }

    public Money(decimal amount, Currency currency = Currency.TRY)
    {
        Amount = Math.Round(amount, currency.GetDecimalPlaces());
        Currency = currency;
    }

    // Factory methods
    public static Money TRY(decimal amount) => new(amount, Currency.TRY);
    public static Money USD(decimal amount) => new(amount, Currency.USD);
    public static Money USDT(decimal amount) => new(amount, Currency.USDT);
    public static Money BTC(decimal amount) => new(amount, Currency.BTC);
    public static Money Zero(Currency currency = Currency.TRY) => new(0, currency);

    // Arithmetic operations
    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount + right.Amount, left.Currency);
    }

    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount - right.Amount, left.Currency);
    }

    public static Money operator *(Money money, decimal multiplier) =>
        new(money.Amount * multiplier, money.Currency);

    public static Money operator *(decimal multiplier, Money money) =>
        money * multiplier;

    public static Money operator /(Money money, decimal divisor)
    {
        if (divisor == 0) throw new DivideByZeroException("Cannot divide money by zero");
        return new Money(money.Amount / divisor, money.Currency);
    }

    // Comparison
    public static bool operator >(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount > right.Amount;
    }

    public static bool operator <(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount < right.Amount;
    }

    public static bool operator >=(Money left, Money right) => !(left < right);
    public static bool operator <=(Money left, Money right) => !(left > right);

    public int CompareTo(Money other)
    {
        EnsureSameCurrency(this, other);
        return Amount.CompareTo(other.Amount);
    }

    // Validations
    public bool IsPositive => Amount > 0;
    public bool IsNegative => Amount < 0;
    public bool IsZero => Amount == 0;

    public Money Abs() => new(Math.Abs(Amount), Currency);
    public Money Negate() => new(-Amount, Currency);

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (left.Currency != right.Currency)
            throw new InvalidOperationException($"Cannot operate on different currencies: {left.Currency} vs {right.Currency}");
    }

    public override string ToString() => $"{Currency.GetSymbol()}{Amount:N}";
    public string ToDisplayString() => $"{Amount:N} {Currency}";
}
