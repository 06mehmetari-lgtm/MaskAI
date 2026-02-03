using MaskAL.EventPlatform.EventSchemas.Base;

namespace MaskAL.EventPlatform.EventSchemas.Trading;

/// <summary>
/// Bir alım-satım işlemi başarıyla gerçekleştiğinde fırlatılan olay.
/// </summary>
public record TradeExecutedEvent : IntegrationEvent
{
    public required string Symbol { get; init; }        // Örn: BTC/USDT
    public decimal Price { get; init; }                 // Örn: 95000.50
    public decimal Quantity { get; init; }              // Örn: 0.5
    public required string BuyerOrderId { get; init; }
    public required string SellerOrderId { get; init; }
    public required string ExecutionType { get; init; } // Maker / Taker

    // İşlem ücreti (Fee)
    public decimal CommissionAsset { get; init; }
}