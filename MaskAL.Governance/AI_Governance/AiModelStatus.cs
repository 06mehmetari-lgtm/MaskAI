namespace MaskAL.Governance.AI_Governance;

/// <summary>
/// AI Modelinin yaşam döngüsü durumu.
/// </summary>
public enum AiModelStatus
{
    /// <summary>
    /// Model henüz eğitim aşamasında.
    /// </summary>
    Training = 0,

    /// <summary>
    /// Eğitim bitti, validasyon testleri yapılıyor.
    /// </summary>
    Validating = 1,

    /// <summary>
    /// Bias (Yanlılık) ve XAI (Açıklanabilirlik) testlerinden geçti, onay bekliyor.
    /// </summary>
    AwaitingApproval = 2,

    /// <summary>
    /// Canlı ortamda (Production) aktif çalışıyor.
    /// </summary>
    Deployed = 3,

    /// <summary>
    /// Performansı düştüğü için geri çekildi (Model Drift).
    /// </summary>
    Retiring = 4,

    /// <summary>
    /// Arşivlendi, artık kullanılmıyor.
    /// </summary>
    Archived = 5
}