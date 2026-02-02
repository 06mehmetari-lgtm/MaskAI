namespace MaskAL.Domain.Trading.Domain.OrderManagement.Aggregates;
public class OrderAggregate { public Guid OrderId { get; set; } public string Status { get; set; } = "Pending"; }
