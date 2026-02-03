namespace MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

/// <summary>
/// Borsa tanımlayıcı - Türk piyasası odaklı.
/// </summary>
public readonly record struct ExchangeId
{
    public string Code { get; }
    public ExchangeType Type { get; }

    private ExchangeId(string code, ExchangeType type)
    {
        Code = code;
        Type = type;
    }

    // Türk Crypto Borsaları
    public static ExchangeId BinanceTR => new("BINANCE_TR", ExchangeType.Crypto);
    public static ExchangeId Paribu => new("PARIBU", ExchangeType.Crypto);
    public static ExchangeId BTCTurk => new("BTCTURK", ExchangeType.Crypto);
    public static ExchangeId Bitexen => new("BITEXEN", ExchangeType.Crypto);
    public static ExchangeId Icrypex => new("ICRYPEX", ExchangeType.Crypto);

    // Global Crypto Borsaları
    public static ExchangeId Binance => new("BINANCE", ExchangeType.Crypto);
    public static ExchangeId Coinbase => new("COINBASE", ExchangeType.Crypto);
    public static ExchangeId Kraken => new("KRAKEN", ExchangeType.Crypto);

    // Türk Hisse Senedi Borsası
    public static ExchangeId BIST => new("BIST", ExchangeType.Stock);

    // Simulation
    public static ExchangeId Simulation => new("SIMULATION", ExchangeType.Simulation);

    public static ExchangeId FromCode(string code)
    {
        return code.ToUpperInvariant() switch
        {
            "BINANCE_TR" or "BINANCETR" => BinanceTR,
            "PARIBU" => Paribu,
            "BTCTURK" => BTCTurk,
            "BITEXEN" => Bitexen,
            "ICRYPEX" => Icrypex,
            "BINANCE" => Binance,
            "COINBASE" => Coinbase,
            "KRAKEN" => Kraken,
            "BIST" => BIST,
            "SIMULATION" or "SIM" => Simulation,
            _ => throw new ArgumentException($"Unknown exchange: {code}")
        };
    }

    public bool IsTurkish => this == BinanceTR || this == Paribu || this == BTCTurk ||
                             this == Bitexen || this == Icrypex || this == BIST;

    public bool SupportsTRY => IsTurkish;

    public override string ToString() => Code;
}

public enum ExchangeType
{
    Crypto = 0,
    Stock = 1,
    Forex = 2,
    Simulation = 99
}
