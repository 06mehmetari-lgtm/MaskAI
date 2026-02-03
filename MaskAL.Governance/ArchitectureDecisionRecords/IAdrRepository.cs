using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MaskAL.Governance.ArchitectureDecisionRecords;

/// <summary>
/// ADR kayıtlarına erişim ve yönetim arayüzü.
/// </summary>
public interface IAdrRepository
{
    /// <summary>
    /// Yeni bir mimari karar kaydeder.
    /// </summary>
    Task<string> CreateAsync(AdrRecord record, CancellationToken cancellationToken = default);

    /// <summary>
    /// ID'ye göre kararı getirir.
    /// </summary>
    Task<AdrRecord?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirli bir durumdaki (Örn: Sadece Accepted) kararları listeler.
    /// </summary>
    Task<IEnumerable<AdrRecord>> GetByStatusAsync(AdrDecisionType status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bir kararı "Deprecated" veya "Superseded" durumuna çeker.
    /// Not: ADR içeriği güncellenmez, sadece statüsü değişir.
    /// </summary>
    Task UpdateStatusAsync(string id, AdrDecisionType newStatus, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tüm kararların özet listesini döner.
    /// </summary>
    Task<IEnumerable<AdrRecord>> GetAllAsync(CancellationToken cancellationToken = default);
}