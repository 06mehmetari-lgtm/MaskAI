using System;
using System.Threading;

namespace MaskAl_UI.Services;

/// <summary>
/// Sanal test coin (TESTUSDT) fiyat servisi. BTC/USDT fiyatı ve 24s hacmini baz alarak
/// hareketi simüle eder; gerçek veri benzeri davranış için al/sat ve kar testinde kullanılır.
/// </summary>
public class TestCoinService
{
    public const string TestSymbol = "TESTUSDT";

    private decimal _currentPrice = 1.0m;
    private decimal _lastBtcPrice;
    private decimal _lastBtcVolume24h;
    private readonly object _lock = new object();
    private readonly Random _rnd = new Random();

    private const decimal MinPrice = 0.10m;
    private const decimal MaxPrice = 100m;
    /// <summary>Her GetPrice çağrısında uygulanan maksimum yüzde hareket (gerçek coin benzeri).</summary>
    private const decimal MaxMovePercent = 0.0015m;
    /// <summary>TEST fiyatı = BTC fiyatı / bu oran (örn. 10000 → TEST ~0.0001*BTC).</summary>
    private const decimal BtcPriceScale = 10000m;

    /// <summary>BTC/USDT fiyatı ve 24s hacmine göre test coin baz fiyatını günceller. Periyodik çağrılır.</summary>
    public void UpdateFromBtc(decimal btcPrice, decimal btcVolume24h)
    {
        if (btcPrice <= 0) return;
        lock (_lock)
        {
            _lastBtcPrice = btcPrice;
            _lastBtcVolume24h = btcVolume24h;
            decimal basePrice = btcPrice / BtcPriceScale;
            decimal volFactor = 1m;
            if (btcVolume24h > 0 && btcVolume24h < 10_000_000m)
                volFactor = 1m + (decimal)(_rnd.NextDouble() - 0.5) * 0.004m;
            decimal noise = (decimal)(_rnd.NextDouble() - 0.5) * 0.002m;
            _currentPrice = Math.Clamp(basePrice * volFactor * (1 + noise), MinPrice, MaxPrice);
        }
    }

    /// <summary>Anlık test coin fiyatı. Her okumada hafif rastgele hareket uygulanır (BTC bazlı simülasyon üzerine).</summary>
    public decimal GetPrice()
    {
        lock (_lock)
        {
            decimal move = (decimal)(_rnd.NextDouble() - 0.5) * 2 * MaxMovePercent;
            _currentPrice = _currentPrice * (1 + move);
            if (_currentPrice < MinPrice) _currentPrice = MinPrice;
            if (_currentPrice > MaxPrice) _currentPrice = MaxPrice;
            return Math.Round(_currentPrice, 8);
        }
    }

    public decimal PeekPrice()
    {
        lock (_lock) return _currentPrice;
    }

    public void Reset(decimal? seedPrice = 1.0m)
    {
        lock (_lock)
        {
            _currentPrice = Math.Clamp(seedPrice ?? 1.0m, MinPrice, MaxPrice);
        }
    }

    /// <summary>Son kullanılan BTC fiyatı (okuma).</summary>
    public decimal LastBtcPrice => _lastBtcPrice;

    /// <summary>Son kullanılan BTC 24s hacmi (okuma).</summary>
    public decimal LastBtcVolume24h => _lastBtcVolume24h;
}
