namespace MaskAL.Governance.AI_Governance;

/// <summary>
/// MaskAL ekosistemindeki yapay zeka modellerinin işlevsel türleri.
/// </summary>
public enum AiModelType
{
    /// <summary>
    /// Gelecek fiyat tahmini (LSTM, Transformer).
    /// </summary>
    PricePrediction = 1,

    /// <summary>
    /// Haber ve sosyal medya duygu analizi (BERT, LLM).
    /// </summary>
    SentimentAnalysis = 2,

    /// <summary>
    /// Anomali ve manipülasyon tespiti (Isolation Forest, Autoencoder).
    /// </summary>
    MarketAnomalyDetection = 3,

    /// <summary>
    /// Kullanıcı dolandırıcılık tespiti.
    /// </summary>
    FraudDetection = 4,

    /// <summary>
    /// Otomatik portföy dengeleme (Reinforcement Learning).
    /// </summary>
    PortfolioOptimization = 5,

    /// <summary>
    /// Kişiye özel yatırım önerisi (Recommender System).
    /// </summary>
    RiskProfiling = 6
}