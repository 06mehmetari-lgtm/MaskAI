namespace MaskAL.Observability.SIEMIntegration.IncidentHooks;

/// <summary>
/// Incident hook - olay müdahale için webhook/callback.
/// </summary>
public interface IIncidentHook
{
    string HookName { get; }
    IncidentHookType Type { get; }
    Task<bool> TriggerAsync(IncidentContext context, CancellationToken ct = default);
}

public enum IncidentHookType
{
    Webhook = 0,
    Email = 1,
    SMS = 2,
    Slack = 3,
    Teams = 4,
    PagerDuty = 5,
    Custom = 99
}

/// <summary>
/// Incident context - hook'a gönderilecek bilgiler.
/// </summary>
public sealed record IncidentContext
{
    public string IncidentId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public AlertRules.SecurityAlert Alert { get; init; } = null!;
    public IncidentPriority Priority { get; init; }
    public string? AssignedTeam { get; init; }
    public IReadOnlyList<string> RelatedAlertIds { get; init; } = Array.Empty<string>();
    public IDictionary<string, string>? AdditionalContext { get; init; }
}

public enum IncidentPriority
{
    P4 = 4, // Low
    P3 = 3, // Medium
    P2 = 2, // High
    P1 = 1  // Critical
}

/// <summary>
/// Webhook incident hook.
/// </summary>
public sealed class WebhookIncidentHook : IIncidentHook
{
    private readonly string _webhookUrl;
    private readonly HttpClient _httpClient;

    public string HookName { get; }
    public IncidentHookType Type => IncidentHookType.Webhook;

    public WebhookIncidentHook(string hookName, string webhookUrl, HttpClient? httpClient = null)
    {
        HookName = hookName;
        _webhookUrl = webhookUrl;
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<bool> TriggerAsync(IncidentContext context, CancellationToken ct = default)
    {
        try
        {
            var payload = System.Text.Json.JsonSerializer.Serialize(new
            {
                incident_id = context.IncidentId,
                timestamp = context.TimestampUtc,
                priority = context.Priority.ToString(),
                alert_type = context.Alert.Type.ToString(),
                alert_severity = context.Alert.Severity.ToString(),
                title = context.Alert.Title,
                description = context.Alert.Description,
                source_ip = context.Alert.SourceIp,
                user_id = context.Alert.UserId,
                recommended_actions = context.Alert.RecommendedActions
            });

            var response = await _httpClient.PostAsync(
                _webhookUrl,
                new StringContent(payload, System.Text.Encoding.UTF8, "application/json"),
                ct
            );

            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Console incident hook - development için.
/// </summary>
public sealed class ConsoleIncidentHook : IIncidentHook
{
    public string HookName => "Console";
    public IncidentHookType Type => IncidentHookType.Custom;

    public Task<bool> TriggerAsync(IncidentContext context, CancellationToken ct = default)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"🚨 INCIDENT [{context.Priority}]: {context.Alert.Title}");
        Console.WriteLine($"   Type: {context.Alert.Type}, Severity: {context.Alert.Severity}");
        Console.WriteLine($"   User: {context.Alert.UserId}, IP: {context.Alert.SourceIp}");
        Console.ResetColor();
        return Task.FromResult(true);
    }
}
