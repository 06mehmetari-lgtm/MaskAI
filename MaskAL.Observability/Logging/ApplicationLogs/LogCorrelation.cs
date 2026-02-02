
namespace MaskAL.Observability.Logging.ApplicationLogs;

public class LogCorrelation
{
    public string TraceId { get; set; } = string.Empty;
    public string SpanId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
}
