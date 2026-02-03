namespace MaskAL.Observability.Logging.AuditLogs;

/// <summary>
/// Audit log interface - immutable, append-only.
/// 
/// NEDEN: SPK/KVKK/GDPR denetim gereksinimleri.
/// Audit log'lar silinemez, değiştirilemez - sadece eklenir.
/// </summary>
public interface IAuditLog
{
    string AuditId { get; }
    DateTime TimestampUtc { get; }
    string CorrelationId { get; }
    AuditCategory Category { get; }
    string Action { get; }
    string? ActorId { get; }
    string? ActorType { get; }
    string? IpAddress { get; }
    bool IsSuccess { get; }
    string? FailureReason { get; }

    /// <summary>
    /// Hash for integrity verification - tamper detection.
    /// </summary>
    string IntegrityHash { get; }
}

public enum AuditCategory
{
    UserAction = 0,
    SystemAction = 1,
    AIDecision = 2,
    DataAccess = 3,
    SecurityEvent = 4,
    ConfigChange = 5
}

/// <summary>
/// Audit sink - append-only storage.
/// </summary>
public interface IAuditSink
{
    string SinkName { get; }
    Task AppendAsync(IAuditLog audit, CancellationToken ct = default);
    Task<IReadOnlyList<IAuditLog>> QueryAsync(AuditQuery query, CancellationToken ct = default);
}

public sealed record AuditQuery
{
    public DateTime? FromUtc { get; init; }
    public DateTime? ToUtc { get; init; }
    public string? ActorId { get; init; }
    public AuditCategory? Category { get; init; }
    public string? CorrelationId { get; init; }
    public int Limit { get; init; } = 100;
}
