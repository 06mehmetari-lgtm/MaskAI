namespace MaskAL.Observability.FraudMonitoring.CaseManagement;

/// <summary>
/// Fraud case - soruşturma dosyası.
/// </summary>
public sealed class FraudCase
{
    public string CaseId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public DateTime LastUpdatedUtc { get; set; } = DateTime.UtcNow;

    public string UserId { get; init; } = string.Empty;
    public CaseStatus Status { get; set; } = CaseStatus.New;
    public CasePriority Priority { get; set; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    public IList<FraudCheckResult> RelatedChecks { get; init; } = new List<FraudCheckResult>();
    public IList<CaseNote> Notes { get; init; } = new List<CaseNote>();
    public IList<CaseAction> Actions { get; init; } = new List<CaseAction>();

    public string? AssignedTo { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public CaseResolution? Resolution { get; set; }
    public decimal? ConfirmedLossAmount { get; set; }
}

public enum CaseStatus
{
    New = 0,
    InProgress = 1,
    Escalated = 2,
    PendingInfo = 3,
    Resolved = 4,
    Closed = 5
}

public enum CasePriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum CaseResolution
{
    ConfirmedFraud = 0,
    FalsePositive = 1,
    InsufficientEvidence = 2,
    UserCleared = 3,
    AccountTerminated = 4,
    Recovered = 5
}

public sealed record CaseNote
{
    public string NoteId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string AuthorId { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public bool IsInternal { get; init; } = true;
}

public sealed record CaseAction
{
    public string ActionId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string ActorId { get; init; } = string.Empty;
    public CaseActionType ActionType { get; init; }
    public string Description { get; init; } = string.Empty;
}

public enum CaseActionType
{
    Created = 0,
    Assigned = 1,
    StatusChanged = 2,
    Escalated = 3,
    NoteAdded = 4,
    AccountFrozen = 5,
    AccountUnfrozen = 6,
    Resolved = 7,
    Reopened = 8
}

/// <summary>
/// Case manager - fraud case lifecycle yönetimi.
/// </summary>
public sealed class FraudCaseManager
{
    private readonly Dictionary<string, FraudCase> _cases = new();

    public FraudCase CreateCase(FraudCheckResult checkResult, string userId)
    {
        var fraudCase = new FraudCase
        {
            UserId = userId,
            Title = $"Fraud Alert: {string.Join(", ", checkResult.TriggeredRules)}",
            Description = checkResult.Explanation ?? "Fraud detected",
            Priority = checkResult.RiskLevel switch
            {
                FraudRiskLevel.Critical => CasePriority.Critical,
                FraudRiskLevel.High => CasePriority.High,
                FraudRiskLevel.Medium => CasePriority.Medium,
                _ => CasePriority.Low
            },
            RelatedChecks = { checkResult }
        };

        fraudCase.Actions.Add(new CaseAction { ActionType = CaseActionType.Created, Description = "Case created from fraud check" });
        _cases[fraudCase.CaseId] = fraudCase;
        return fraudCase;
    }

    public void AssignCase(string caseId, string assigneeId)
    {
        if (_cases.TryGetValue(caseId, out var fraudCase))
        {
            fraudCase.AssignedTo = assigneeId;
            fraudCase.AssignedAt = DateTime.UtcNow;
            fraudCase.Status = CaseStatus.InProgress;
            fraudCase.Actions.Add(new CaseAction { ActorId = assigneeId, ActionType = CaseActionType.Assigned, Description = $"Assigned to {assigneeId}" });
        }
    }

    public void ResolveCase(string caseId, CaseResolution resolution, string resolverId, string? notes = null)
    {
        if (_cases.TryGetValue(caseId, out var fraudCase))
        {
            fraudCase.Status = CaseStatus.Resolved;
            fraudCase.Resolution = resolution;
            fraudCase.ResolvedAt = DateTime.UtcNow;
            fraudCase.Actions.Add(new CaseAction { ActorId = resolverId, ActionType = CaseActionType.Resolved, Description = $"Resolved as {resolution}" });
            if (!string.IsNullOrEmpty(notes))
            {
                fraudCase.Notes.Add(new CaseNote { AuthorId = resolverId, Content = notes });
            }
        }
    }

    public IEnumerable<FraudCase> GetOpenCases() => _cases.Values.Where(c => c.Status < CaseStatus.Resolved);
    public IEnumerable<FraudCase> GetCasesForUser(string userId) => _cases.Values.Where(c => c.UserId == userId);
    public FraudCase? GetCase(string caseId) => _cases.GetValueOrDefault(caseId);
}
