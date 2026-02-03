using System.Threading;
using System.Threading.Tasks;

namespace MaskAL.Governance.AI_Governance;

/// <summary>
/// AI modellerinin sisteme kabulü ve denetimi için kurallar.
/// </summary>
public interface IAiGovernancePolicy
{
    /// <summary>
    /// Yeni eğitilmiş bir modelin kartını sisteme kaydeder.
    /// </summary>
    Task<string> RegisterModelAsync(AiModelCard modelCard, CancellationToken cancellationToken = default);

    /// <summary>
    /// Modelin canlıya (Production) alınıp alınamayacağını denetler.
    /// XAI skoru düşükse veya Bias yüksekse RED döner.
    /// </summary>
    Task<bool> ValidateForDeploymentAsync(string modelId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Modelde "Drift" (Performans kayması) olup olmadığını kontrol eder.
    /// </summary>
    /// <param name="currentAccuracy">Canlı ortamdaki son doğruluk oranı</param>
    Task CheckForModelDriftAsync(string modelId, double currentAccuracy, CancellationToken cancellationToken = default);

    /// <summary>
    /// Modeli emekliye ayırır (Retire).
    /// </summary>
    Task RetireModelAsync(string modelId, string reason, CancellationToken cancellationToken = default);
}