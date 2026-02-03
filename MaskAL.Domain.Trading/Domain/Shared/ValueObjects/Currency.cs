namespace MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

/// <summary>
/// Para birimi - TRY varsayılan.
/// 
/// NEDEN: Türk kullanıcı odaklı sistem, TRY ana para birimi.
/// Crypto ve fiat para birimlerini destekler.
/// </summary>
public enum Currency
{
    // Fiat Para Birimleri
    TRY = 0,    // Türk Lirası (varsayılan)
    USD = 1,    // Amerikan Doları
    EUR = 2,    // Euro
    GBP = 3,    // İngiliz Sterlini

    // Stablecoin
    USDT = 10,  // Tether
    USDC = 11,  // USD Coin
    BUSD = 12,  // Binance USD

    // Crypto
    BTC = 100,  // Bitcoin
    ETH = 101,  // Ethereum
    BNB = 102,  // Binance Coin
    XRP = 103,  // Ripple
    SOL = 104,  // Solana
    AVAX = 105, // Avalanche
    DOGE = 106, // Dogecoin
    ADA = 107   // Cardano
}

public static class CurrencyExtensions
{
    /// <summary>
    /// Fiat para birimi mi?
    /// </summary>
    public static bool IsFiat(this Currency currency) =>
        currency is Currency.TRY or Currency.USD or Currency.EUR or Currency.GBP;

    /// <summary>
    /// Stablecoin mi?
    /// </summary>
    public static bool IsStablecoin(this Currency currency) =>
        currency is Currency.USDT or Currency.USDC or Currency.BUSD;

    /// <summary>
    /// Crypto mu?
    /// </summary>
    public static bool IsCrypto(this Currency currency) =>
        (int)currency >= 100 || currency.IsStablecoin();

    /// <summary>
    /// Ondalık hassasiyet.
    /// </summary>
    public static int GetDecimalPlaces(this Currency currency) => currency switch
    {
        // Fiat - 2 decimal
        Currency.TRY or Currency.USD or Currency.EUR or Currency.GBP => 2,
        // Stablecoin - 2 decimal
        Currency.USDT or Currency.USDC or Currency.BUSD => 2,
        // BTC - 8 decimal (satoshi)
        Currency.BTC => 8,
        // Diğer crypto - 4-6 decimal
        _ => 6
    };

    /// <summary>
    /// Para birimi sembolü.
    /// </summary>
    public static string GetSymbol(this Currency currency) => currency switch
    {
        Currency.TRY => "₺",
        Currency.USD => "$",
        Currency.EUR => "€",
        Currency.GBP => "£",
        _ => currency.ToString()
    };
}
