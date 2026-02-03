namespace MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

/// <summary>
/// Trading pair - işlem çifti (BTC/TRY, ETH/TRY).
/// 
/// Base: Alınan/satılan varlık (BTC)
/// Quote: Karşılığında kullanılan para birimi (TRY)
/// </summary>
public readonly record struct TradingPair
{
    public Currency Base { get; }
    public Currency Quote { get; }
    public string Symbol { get; }

    public TradingPair(Currency baseCurrency, Currency quoteCurrency)
    {
        Base = baseCurrency;
        Quote = quoteCurrency;
        Symbol = $"{baseCurrency}/{quoteCurrency}";
    }

    // Common TRY pairs
    public static TradingPair BTC_TRY => new(Currency.BTC, Currency.TRY);
    public static TradingPair ETH_TRY => new(Currency.ETH, Currency.TRY);
    public static TradingPair USDT_TRY => new(Currency.USDT, Currency.TRY);
    public static TradingPair BNB_TRY => new(Currency.BNB, Currency.TRY);
    public static TradingPair SOL_TRY => new(Currency.SOL, Currency.TRY);
    public static TradingPair XRP_TRY => new(Currency.XRP, Currency.TRY);
    public static TradingPair AVAX_TRY => new(Currency.AVAX, Currency.TRY);
    public static TradingPair DOGE_TRY => new(Currency.DOGE, Currency.TRY);

    // Common USDT pairs
    public static TradingPair BTC_USDT => new(Currency.BTC, Currency.USDT);
    public static TradingPair ETH_USDT => new(Currency.ETH, Currency.USDT);

    /// <summary>
    /// Parse from string (e.g., "BTC/TRY", "BTCTRY", "BTC_TRY")
    /// </summary>
    public static TradingPair Parse(string symbol)
    {
        var normalized = symbol.ToUpperInvariant().Replace("_", "/");

        // Try split by /
        if (normalized.Contains('/'))
        {
            var parts = normalized.Split('/');
            if (parts.Length == 2 &&
                Enum.TryParse<Currency>(parts[0], out var baseCurrency) &&
                Enum.TryParse<Currency>(parts[1], out var quoteCurrency))
            {
                return new TradingPair(baseCurrency, quoteCurrency);
            }
        }

        // Try common patterns (BTCTRY -> BTC/TRY)
        foreach (var quote in new[] { "TRY", "USDT", "USD", "EUR", "BUSD" })
        {
            if (normalized.EndsWith(quote))
            {
                var baseStr = normalized[..^quote.Length];
                if (Enum.TryParse<Currency>(baseStr, out var baseCurrency) &&
                    Enum.TryParse<Currency>(quote, out var quoteCurrency))
                {
                    return new TradingPair(baseCurrency, quoteCurrency);
                }
            }
        }

        throw new ArgumentException($"Invalid trading pair: {symbol}");
    }

    public static bool TryParse(string symbol, out TradingPair pair)
    {
        try
        {
            pair = Parse(symbol);
            return true;
        }
        catch
        {
            pair = default;
            return false;
        }
    }

    /// <summary>
    /// Ters çevir (BTC/TRY -> TRY/BTC)
    /// </summary>
    public TradingPair Invert() => new(Quote, Base);

    public override string ToString() => Symbol;
}
