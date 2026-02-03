namespace MaskAL.Observability.SIEMIntegration.SecurityEventMappers;

/// <summary>
/// Security event mapper - iç event'leri SIEM formatına dönüştürür.
/// CEF (Common Event Format) ve LEEF (Log Event Extended Format) destekli.
/// </summary>
public sealed class SecurityEventMapper
{
    /// <summary>
    /// CEF formatına dönüştür (ArcSight, Splunk uyumlu).
    /// </summary>
    public string ToCEF(LogForwarders.SecurityLogEntry entry)
    {
        // CEF Format: CEF:Version|Device Vendor|Device Product|Device Version|Signature ID|Name|Severity|Extension
        var severity = entry.Severity switch
        {
            LogForwarders.SecurityEventSeverity.Critical => 10,
            LogForwarders.SecurityEventSeverity.High => 7,
            LogForwarders.SecurityEventSeverity.Medium => 4,
            _ => 1
        };

        var extension = new List<string>();
        if (!string.IsNullOrEmpty(entry.SourceIp)) extension.Add($"src={entry.SourceIp}");
        if (!string.IsNullOrEmpty(entry.TargetIp)) extension.Add($"dst={entry.TargetIp}");
        if (!string.IsNullOrEmpty(entry.UserId)) extension.Add($"suser={entry.UserId}");
        if (!string.IsNullOrEmpty(entry.Action)) extension.Add($"act={entry.Action}");
        if (!string.IsNullOrEmpty(entry.Outcome)) extension.Add($"outcome={entry.Outcome}");
        extension.Add($"rt={entry.TimestampUtc:O}");

        return $"CEF:0|MaskAL|Observability|1.0|{entry.EventType}|{entry.Description}|{severity}|{string.Join(" ", extension)}";
    }

    /// <summary>
    /// LEEF formatına dönüştür (QRadar uyumlu).
    /// </summary>
    public string ToLEEF(LogForwarders.SecurityLogEntry entry)
    {
        // LEEF Format: LEEF:Version|Vendor|Product|Version|EventID|key=value\t...
        var fields = new List<string>
        {
            $"devTime={entry.TimestampUtc:O}",
            $"sev={entry.Severity}",
            $"cat={entry.EventType}"
        };

        if (!string.IsNullOrEmpty(entry.SourceIp)) fields.Add($"src={entry.SourceIp}");
        if (!string.IsNullOrEmpty(entry.UserId)) fields.Add($"usrName={entry.UserId}");
        if (!string.IsNullOrEmpty(entry.Description)) fields.Add($"msg={entry.Description}");

        return $"LEEF:1.0|MaskAL|Observability|1.0|{entry.EventId}|{string.Join("\t", fields)}";
    }

    /// <summary>
    /// Audit log'u security event'e dönüştür.
    /// </summary>
    public LogForwarders.SecurityLogEntry FromAuditLog(Logging.AuditLogs.IAuditLog audit)
    {
        return new LogForwarders.SecurityLogEntry
        {
            EventId = audit.AuditId,
            TimestampUtc = audit.TimestampUtc,
            EventType = audit.Category.ToString(),
            Source = "AuditLog",
            SourceIp = audit.IpAddress,
            UserId = audit.ActorId,
            Action = audit.Action,
            Outcome = audit.IsSuccess ? "Success" : "Failure",
            Description = audit.FailureReason ?? audit.Action,
            Severity = audit.IsSuccess ? LogForwarders.SecurityEventSeverity.Low : LogForwarders.SecurityEventSeverity.Medium
        };
    }
}
