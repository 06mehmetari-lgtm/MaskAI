using System;
using System.Threading;
using System.Threading.Tasks;

namespace MaskAL.Governance.CompliancePolicies;

/// <summary>
/// Veri türü sınıflandırması.
/// </summary>
public enum DataSensitivityLevel
{
    Public,         // Halka açık veriler (Haberler, KAP)
    Internal,       // Şirket içi loglar
    Confidential,   // Kullanıcı işlemleri, portföy durumu
    StrictlyConfidential // Kimlik fotokopisi, biyometrik veri, şifreler
}

/// <summary>
/// Veri saklama ve imha politikalarını yöneten kontrat.
/// </summary>
public interface IDataRetentionPolicy
{
    /// <summary>
    /// Belirtilen veri türü için yasal saklama süresini (Yıl) döner.
    /// Örn: TransactionLog -> 10 Yıl.
    /// </summary>
    int GetRetentionPeriodYears(DataSensitivityLevel dataLevel, RegulationType regulation);

    /// <summary>
    /// Verinin silinmeye uygun olup olmadığını denetler.
    /// </summary>
    /// <param name="dataId">Veri kaydının ID'si</param>
    /// <param name="creationDate">Oluşturulma tarihi</param>
    Task<bool> IsEligibleForPurgeAsync(string dataId, DateTime creationDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yasal dondurma (Legal Hold) işlemi.
    /// Bir kullanıcı hakkında MASAK soruşturması varsa, verileri asla silinmemelidir.
    /// </summary>
    Task PlaceLegalHoldAsync(string entityId, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Veriyi geri döndürülemez şekilde (Secure Delete/Wipe) imha eder.
    /// KVKK "Unutulma Hakkı" gereği.
    /// </summary>
    Task SecureWipeAsync(string entityId, CancellationToken cancellationToken = default);
}