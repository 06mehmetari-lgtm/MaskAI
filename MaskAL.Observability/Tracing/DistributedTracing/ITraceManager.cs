namespace MaskAL.Observability.Tracing.DistributedTracing;

public interface ITraceManager
{
    void StartTrace(string operationName);
    void AddTag(string key, string value);
    void EndTrace();
}
