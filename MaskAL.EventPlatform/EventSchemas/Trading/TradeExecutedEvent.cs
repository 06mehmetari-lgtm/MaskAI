namespace MaskAL.EventPlatform.EventSchemas.Trading;
using MaskAL.EventPlatform.EventSchemas.Base;

public class TradeExecutedEvent : IntegrationEvent
{
    public string OrderId { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
    public string ExecutionVenue { get; set; } = string.Empty;
    public DateTime TradeTime { get; set; }
}
