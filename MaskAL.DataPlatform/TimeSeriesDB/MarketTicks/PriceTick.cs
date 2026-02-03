using System;

namespace MaskAL.DataPlatform.TimeSeriesDB.MarketTicks;

/// <summary>
/// Zaman serisi veritabanında saklanacak fiyat verisi.
/// InfluxDB "Measurement" yapısına uygundur.
/// </summary>
public class PriceTick
{
    // Tag: Üzerinden sorgu atılacak alan (Indexli)
    public string Symbol { get; set; } // BTC/USDT

    // Field: Değerler
    public double Price { get; set; }
    public double Volume { get; set; }

    // Timestamp: Zaman damgası (Nanosecond precision)
    public DateTime Time { get; set; }
}