using System.Threading.Tasks;
using MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;
using MaskAL.Domain.Trading.Domain.Signals.Events; // Cross-domain referansı

namespace MaskAL.Domain.News.Domain.EventDrivenSignals.Services;

/// <summary>
/// Haber duyarlılığı ve piyasa verilerini kullanarak 
/// olay tabanlı (event-driven) sinyaller üreten motor arayüzü.
/// </summary>
public interface ISignalGenerator
{
    /// <summary>
    /// Tek bir duygu skoru üzerinden anlık sinyal üretir.
    /// </summary>
    /// <param name="symbol">İlgili varlık (Örn: BTCUSDT)</param>
    /// <param name="sentiment">NLP motorundan gelen skor paketi</param>
    /// <returns>Üretilen sinyal olayı veya fırsat yoksa null</returns>
    Task<SignalGeneratedEvent?> GenerateSignalAsync(string symbol, SentimentScore sentiment);

    /// <summary>
    /// Belirli bir zaman dilimindeki haber yoğunluğunu analiz ederek sinyal üretir.
    /// (Trend analizi için kullanılır)
    /// </summary>
    /// <param name="symbol">İlgili varlık</param>
    /// <param name="sentiments">Haber duyarlılığı listesi</param>
    Task<SignalGeneratedEvent?> GenerateTrendSignalAsync(string symbol, IEnumerable<SentimentScore> sentiments);

    /// <summary>
    /// Stratejinin güven eşiğini (Threshold) belirler.
    /// </summary>
    decimal ConfidenceThreshold { get; }
}