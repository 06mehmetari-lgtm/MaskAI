using System;
using System.Collections.Generic;

namespace MaskAL.Governance.AI_Governance;

/// <summary>
/// Bir AI modelinin kimlik kartı.
/// Modelin nasıl eğitildiği, sınırları ve etik uyumluluğu burada belgelenir.
/// </summary>
public record AiModelCard
{
    /// <summary>
    /// Modelin Benzersiz ID'si (Örn: MODEL-PRICE-BTC-V2)
    /// </summary>
    public required string ModelId { get; init; }

    /// <summary>
    /// Versiyon numarası (SemVer uyumlu: 1.0.2)
    /// </summary>
    public required string Version { get; init; }

    public AiModelType ModelType { get; init; }

    public AiModelStatus Status { get; init; }

    /// <summary>
    /// Kullanılan algoritma (XGBoost, LSTM, Transformer vb.)
    /// </summary>
    public required string Algorithm { get; init; }

    /// <summary>
    /// Eğitildiği veri setinin ID'si (DataGovernance katmanına referans).
    /// Lineage takibi için zorunlu.
    /// </summary>
    public required string TrainingDatasetId { get; init; }

    /// <summary>
    /// Modelin doğruluğu (Accuracy, F1-Score, RMSE).
    /// </summary>
    public Dictionary<string, double> PerformanceMetrics { get; init; } = new();

    /// <summary>
    /// Kullanılan Açıklanabilirlik (XAI) Yöntemi.
    /// Örn: "SHAP", "LIME", "AttentionMap"
    /// </summary>
    public required string ExplainabilityFramework { get; init; }

    /// <summary>
    /// Tarafsızlık test sonuçları.
    /// Örn: {"GenderBias": 0.01, "WealthBias": 0.05}
    /// </summary>
    public Dictionary<string, double> BiasMetrics { get; init; } = new();

    /// <summary>
    /// Modeli onaylayan yetkili (İnsan denetimi şarttır).
    /// </summary>
    public string? ApprovedBy { get; init; }

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? DeployedAt { get; init; }
}