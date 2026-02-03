using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MaskAL.Observability.Logging.AuditLogs;

/// <summary>
/// User action audit - kullanıcı eylemlerini kaydeder.
/// 
/// SPK GEREKSİNİMİ: Kim, ne zaman, ne yaptı?
/// </summary>
public sealed record UserActionAudit : IAuditLog
{
    public string AuditId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
    public AuditCategory Category => AuditCategory.UserAction;
    public string Action { get; init; } = string.Empty;
    public string? ActorId { get; init; }
    public string? ActorType { get; init; } = "User";
    public string? IpAddress { get; init; }
    public bool IsSuccess { get; init; } = true;
    public string? FailureReason { get; init; }

    // UserAction specific
    public UserActionType ActionType { get; init; }
    public string? ResourceType { get; init; }
    public string? ResourceId { get; init; }
    public string? OldValue { get; init; }
    public string? NewValue { get; init; }
    public string? UserAgent { get; init; }
    public string? SessionId { get; init; }

    private string? _integrityHash;
    public string IntegrityHash => _integrityHash ??= ComputeHash();

    private string ComputeHash()
    {
        var data = $"{AuditId}|{TimestampUtc:O}|{ActorId}|{Action}|{ResourceId}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(bytes);
    }
}

public enum UserActionType
{
    Login = 0,
    Logout = 1,
    PasswordChange = 2,
    ProfileUpdate = 3,
    SettingsChange = 4,
    OrderPlaced = 5,
    OrderCancelled = 6,
    WalletDeposit = 7,
    WalletWithdraw = 8,
    APIKeyCreated = 9,
    APIKeyRevoked = 10,
    TwoFactorEnabled = 11,
    TwoFactorDisabled = 12
}
