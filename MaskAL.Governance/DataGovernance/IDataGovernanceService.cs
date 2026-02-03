using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MaskAL.Governance.DataGovernance;

public interface IDataGovernanceService
{
    /// <summary>
    /// Yeni bir veri varlığını kataloğa ekler.
    /// </summary>
    Task RegisterAssetAsync(DataAsset asset, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bir veriye kimlerin eriştiğini denetler (Audit).
    /// </summary>
    Task LogDataAccessAsync(string assetId, string userId, string action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verinin soy ağacını (Lineage) çıkarır.
    /// Bu veri hangi tablolardan geçip bu hale geldi?
    /// </summary>
    Task<List<string>> GetLineageAsync(string assetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verilen veri setinin AI eğitimi için uygun olup olmadığını,
    /// kalite kurallarını çalıştırarak raporlar.
    /// </summary>
    Task<bool> ValidateForAiTrainingAsync(string assetId, CancellationToken cancellationToken = default);
}