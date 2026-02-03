namespace MaskAL.Observability.Logging.ApplicationLogs;

/// <summary>
/// Structured error/exception logs.
/// </summary>
public sealed record ErrorLog : ILogEntry
{
    public string LogId { get; init; } = Guid.NewGuid().ToString("N");
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public ObservabilityLogLevel Level { get; init; } = ObservabilityLogLevel.Error;
    public string Source { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IDictionary<string, object>? Properties { get; init; }

    // ErrorLog specific
    public string ExceptionType { get; init; } = string.Empty;
    public string? ExceptionMessage { get; init; }
    public string? StackTrace { get; init; }
    public string? InnerExceptionType { get; init; }
    public string? InnerExceptionMessage { get; init; }
    public ErrorCategory Category { get; init; }
    public bool IsHandled { get; init; }
    public int? HttpStatusCode { get; init; }
    public string? RequestPath { get; init; }

    public static ErrorLog FromException(Exception ex, string correlationId, string source)
    {
        return new ErrorLog
        {
            CorrelationId = correlationId,
            Source = source,
            Message = ex.Message,
            ExceptionType = ex.GetType().Name,
            ExceptionMessage = ex.Message,
            StackTrace = ex.StackTrace,
            InnerExceptionType = ex.InnerException?.GetType().Name,
            InnerExceptionMessage = ex.InnerException?.Message,
            Level = ex is OperationCanceledException ? ObservabilityLogLevel.Warning : ObservabilityLogLevel.Error
        };
    }
}

public enum ErrorCategory
{
    Unknown = 0,
    Validation = 1,
    Authentication = 2,
    Authorization = 3,
    NotFound = 4,
    Conflict = 5,
    ExternalService = 6,
    Database = 7,
    Infrastructure = 8,
    Business = 9
}
