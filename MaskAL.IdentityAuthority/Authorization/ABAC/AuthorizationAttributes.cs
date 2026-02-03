namespace MaskAL.IdentityAuthority.Authorization.ABAC;

/// <summary>
/// ABAC motorunun karar verirken baktığı parametreler.
/// </summary>
public record AuthorizationContext
{
    // Kullanıcı ile ilgili nitelikler
    public required string UserId { get; init; }
    public List<string> Roles { get; init; } = new();
    public int RiskScore { get; init; } // 0-100 arası (100 = Çok Riskli)
    public bool IsKycVerified { get; init; }
    public string CountryCode { get; init; } // Örn: "TR"

    // Ortam ile ilgili nitelikler
    public DateTime RequestTime { get; init; } = DateTime.UtcNow;
    public string IpAddress { get; init; } = string.Empty;

    // İşlem ile ilgili nitelikler
    public required string Resource { get; init; } // Örn: "Withdrawal"
    public required string Action { get; init; }   // Örn: "Execute"
    public decimal TransactionAmount { get; init; } // İşlem tutarı
}