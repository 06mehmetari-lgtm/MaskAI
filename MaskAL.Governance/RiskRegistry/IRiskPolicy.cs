using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MaskAL.Governance.RiskRegistry;

/// <summary>
/// Risklerin değerlendirilmesi ve kaydedilmesi için gerekli kontratlar.
/// </summary>
public interface IRiskPolicy
{
    /// <summary>
    /// Yeni bir riski sisteme kaydeder.
    /// </summary>
    Task<string> RegisterRiskAsync(RiskItem risk, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kritik seviyedeki (High ve Critical) riskleri getirir.
    /// Dashboard'da kırmızı alarm olarak gösterilecek liste budur.
    /// </summary>
    Task<IEnumerable<RiskItem>> GetCriticalRisksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirli bir AI modelinin güvenilirlik riskini analiz eder.
    /// XAI (Explainability) katmanından gelen verilerle beslenir.
    /// </summary>
    /// <param name="modelId">Analiz edilecek AI modelinin ID'si</param>
    /// <param name="biasScore">Tespit edilen önyargı skoru</param>
    Task AssessAiModelRiskAsync(string modelId, double biasScore, CancellationToken cancellationToken = default);

    /// <summary>
    /// Riski azaltmak için alınan önlemi (Mitigation) işler ve statüyü günceller.
    /// </summary>
    Task MitigateRiskAsync(string riskId, string actionTaken, CancellationToken cancellationToken = default);
}