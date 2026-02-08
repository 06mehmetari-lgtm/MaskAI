namespace MaskAL.Domain.TradingBot.Interfaces;

public interface IBinanceRestClient
{
    /// <summary>
    /// Tüm coinlerin 24 saatlik ticker bilgisini getirir
    /// </summary>
    Task<List<Models.Ticker>> Get24hTickerAsync();
    
    /// <summary>
    /// Belirli bir coinin 24 saatlik ticker bilgisini getirir
    /// </summary>
    Task<Models.Ticker> Get24hTickerAsync(string symbol);
    
    /// <summary>
    /// Belirli bir coinin anlık fiyatını getirir
    /// </summary>
    Task<decimal> GetPriceAsync(string symbol);
    
    /// <summary>
    /// Mum verilerini getirir (OHLCV)
    /// </summary>
    /// <param name="symbol">Coin çifti (örn: BTCUSDT)</param>
    /// <param name="interval">Zaman aralığı (1m, 5m, 15m, 1h, 4h, 1d)</param>
    /// <param name="limit">Kaç mum? (max 1000)</param>
    Task<List<Models.Kline>> GetKlinesAsync(string symbol, string interval, int limit = 100);
    
    /// <summary>
    /// Orderbook (emir defteri) getirir
    /// </summary>
    /// <param name="symbol">Coin çifti</param>
    /// <param name="limit">Derinlik (5, 10, 20, 50, 100, 500, 1000)</param>
    Task<Models.OrderBook> GetOrderBookAsync(string symbol, int limit = 20);
    
    /// <summary>
    /// Son işlemleri getirir
    /// </summary>
    Task<List<Models.Trade>> GetRecentTradesAsync(string symbol, int limit = 100);

    /// <summary>
    /// Kaldıraç türevleri (Binance Futures USDT-M) 24 saatlik ticker listesi.
    /// Aynı sembol isimleri (BTCUSDT vb.) ile spot taraması ile karşılaştırma için kullanılır.
    /// </summary>
    Task<List<Models.Ticker>> Get24hFuturesTickerAsync();

    /// <summary>
    /// Kaldıraç piyasası funding rate (son oran). Pozitif = long'lar short'lara ödeme.
    /// </summary>
    Task<decimal> GetFundingRateAsync(string symbol);

    /// <summary>
    /// Kaldıraç piyasası açık pozisyon toplamı (open interest).
    /// </summary>
    Task<decimal> GetOpenInterestAsync(string symbol);
}
