using System;

namespace MaskAL.DataPlatform.OLTP.TransactionLogs;

public record AuditLogEntry
{
    public Guid LogId { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string UserId { get; init; }
    public string Action { get; init; } // "LOGIN", "TRADE_BUY", "WITHDRAW"
    public string EntityId { get; init; }
    public string OldValue { get; init; }
    public string NewValue { get; init; }
    public string ClientIp { get; init; }
}

public class AuditCore
{
    public void LogAction(AuditLogEntry entry)
    {
        // Bu veriyi değiştirelemez bir tabloya (Append-Only) yazar.
        // Asenkron olarak kuyruğa atabilir.
    }
}