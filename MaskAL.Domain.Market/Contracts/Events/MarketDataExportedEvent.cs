using System;
using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.Domain.Market.Domain.Events;

/// <summary>
/// Toplu piyasa verisinin dışa aktarıldığını (Export) bildiren kontrat.
/// Data Lake veya AI Model Training süreçlerini başlatır.
/// </summary>
public record MarketDataExportedEvent : IntegrationEvent
{
    /// <summary>
    /// Aktarılan veri paketinin benzersiz ismi (Örn: "BTC_TICKS_2026_02_03_2100.parquet")
    /// </summary>
    public required string ExportId { get; init; }

    /// <summary>
    /// Verinin bulunduğu güvenli adres (S3 Bucket, Blob Storage veya Lake Path)
    /// </summary>
    public required string StorageLocation { get; init; }

    public DateTime DataRangeStart { get; init; }

    public DateTime DataRangeEnd { get; init; }

    /// <summary>
    /// Veri tipi: "TickData", "OHLCV", "OrderBookSnapshot"
    /// </summary>
    public required string DataType { get; init; }

    public long RecordCount { get; init; }
}