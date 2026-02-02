namespace MaskAL.DataPlatform.OLTP.TransactionLogs;
public class LedgerTable { public Guid EntryId { get; set; } public string Operation { get; set; } = "INSERT"; public string HashValue { get; set; } = string.Empty; }
public class AuditTrigger { public void OnChange() { /* CDC logic */ } }
