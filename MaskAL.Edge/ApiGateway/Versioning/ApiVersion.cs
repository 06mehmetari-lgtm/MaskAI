namespace MaskAL.Edge.ApiGateway.Versioning;

/// <summary>
/// API version tanımı.
/// </summary>
public sealed class ApiVersion
{
    public string Version { get; init; } = "v1";
    public string? MinSupportedVersion { get; init; }
    public DateTime? DeprecationDate { get; init; }
    public DateTime? SunsetDate { get; init; }
    public bool IsDeprecated => DeprecationDate.HasValue && DateTime.UtcNow >= DeprecationDate.Value;
    public bool IsSunset => SunsetDate.HasValue && DateTime.UtcNow >= SunsetDate.Value;
    public bool IsSupported => !IsSunset;
}
