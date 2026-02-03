using System.Security.Cryptography;
using System.Text;

namespace MaskAL.Observability.Logging.AuditLogs;

/// <summary>
/// System action audit - sistem olaylarını kaydeder.
/// </summary>
public sealed record SystemActionAudit : IAuditLog
{
    public string AuditId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
    public AuditCategory Category => AuditCategory.SystemAction;
    public string Action { get; init; } = string.Empty;
    public string? ActorId { get; init; }
    public string? ActorType { get; init; } = "System";
    public string? IpAddress { get; init; }
    public bool IsSuccess { get; init; } = true;
    public string? FailureReason { get; init; }

    // SystemAction specific
    public SystemActionType ActionType { get; init; }
    public string? ServiceName { get; init; }
    public string? ComponentName { get; init; }
    public string? ChangeDescription { get; init; }
    public string? PreviousState { get; init; }
    public string? NewState { get; init; }
    public string? TriggeredBy { get; init; }

    private string? _integrityHash;
    public string IntegrityHash => _integrityHash ??= ComputeHash();

    private string ComputeHash()
    {
        var data = $"{AuditId}|{TimestampUtc:O}|{ServiceName}|{Action}|{ActionType}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(bytes);
    }
}

public enum SystemActionType
{
    Deployment = 0,
    ConfigChange = 1,
    ServiceStart = 2,
    ServiceStop = 3,
    ScheduledJob = 4,
    Failover = 5,
    ScaleUp = 6,
    ScaleDown = 7,
    BackupCreated = 8,
    BackupRestored = 9,
    CacheCleared = 10,
    CircuitBreakerOpened = 11,
    CircuitBreakerClosed = 12
}
