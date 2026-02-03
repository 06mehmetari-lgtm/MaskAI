using System.Security.Cryptography;
using System.Text;

namespace MaskAL.Observability.Logging.AuditLogs;

/// <summary>
/// Data Access Audit - kişisel verilere erişim kaydı.
/// 
/// KVKK GEREKSİNİMİ: Kim, hangi kişisel veriye, ne zaman erişti?
/// GDPR Article 30 - Records of processing activities.
/// </summary>
public sealed record DataAccessAudit : IAuditLog
{
    public string AuditId { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
    public AuditCategory Category => AuditCategory.DataAccess;
    public string Action { get; init; } = string.Empty;
    public string? ActorId { get; init; }
    public string? ActorType { get; init; }
    public string? IpAddress { get; init; }
    public bool IsSuccess { get; init; } = true;
    public string? FailureReason { get; init; }

    // DataAccess specific - KVKK/GDPR CRITICAL
    /// <summary>
    /// Erişim türü.
    /// </summary>
    public DataAccessType AccessType { get; init; }

    /// <summary>
    /// Erişilen veri kategorisi.
    /// </summary>
    public PersonalDataCategory DataCategory { get; init; }

    /// <summary>
    /// Veri sahibinin ID'si (data subject).
    /// </summary>
    public string? DataSubjectId { get; init; }

    /// <summary>
    /// Erişilen tablo/collection.
    /// </summary>
    public string? TableName { get; init; }

    /// <summary>
    /// Erişilen alanlar.
    /// </summary>
    public IReadOnlyList<string> AccessedFields { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Erişim gerekçesi.
    /// </summary>
    public string? LegalBasis { get; init; }

    /// <summary>
    /// Erişim için yasal dayanak.
    /// </summary>
    public LegalBasisType LegalBasisType { get; init; }

    /// <summary>
    /// Veri dışarı aktarıldı mı?
    /// </summary>
    public bool WasExported { get; init; }

    /// <summary>
    /// Aktarım hedefi (varsa).
    /// </summary>
    public string? ExportDestination { get; init; }

    /// <summary>
    /// Kayıt sayısı.
    /// </summary>
    public int RecordCount { get; init; }

    private string? _integrityHash;
    public string IntegrityHash => _integrityHash ??= ComputeHash();

    private string ComputeHash()
    {
        var data = $"{AuditId}|{TimestampUtc:O}|{ActorId}|{DataSubjectId}|{AccessType}|{string.Join(",", AccessedFields)}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(bytes);
    }
}

public enum DataAccessType
{
    Read = 0,
    Create = 1,
    Update = 2,
    Delete = 3,
    Export = 4,
    Print = 5,
    Share = 6
}

public enum PersonalDataCategory
{
    BasicIdentity = 0,      // Ad, soyad
    ContactInfo = 1,        // Email, telefon
    FinancialData = 2,      // Hesap bilgileri, bakiye
    TransactionHistory = 3, // İşlem geçmişi
    LocationData = 4,       // IP, konum
    BiometricData = 5,      // Parmak izi, yüz tanıma
    HealthData = 6,         // Sağlık bilgileri
    BehavioralData = 7      // Kullanım alışkanlıkları
}

public enum LegalBasisType
{
    Consent = 0,            // Açık rıza
    Contract = 1,           // Sözleşme gereği
    LegalObligation = 2,    // Yasal zorunluluk
    VitalInterest = 3,      // Hayati çıkar
    PublicInterest = 4,     // Kamu yararı
    LegitimateInterest = 5  // Meşru menfaat
}
