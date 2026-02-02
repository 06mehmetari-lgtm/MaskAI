namespace MaskAL.EventPlatform.EventSchemas.Base;

public abstract class IntegrationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string SourceService { get; set; } = string.Empty;
    public int SchemaVersion { get; set; } = 1;
    public string TraceId { get; set; } = Guid.NewGuid().ToString();
}
