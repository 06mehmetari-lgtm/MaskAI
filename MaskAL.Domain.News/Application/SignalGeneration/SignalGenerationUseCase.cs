using System;
using System.Threading.Tasks;
using MaskAL.Domain.Trading.Domain.Signals.Events;

namespace MaskAL.Domain.Trading.Application.SignalGeneration;

/// <summary>
/// Piyasa verisi ve haber analizini harmanlayarak işlem sinyali üretir.
/// </summary>
public class SignalGenerationUseCase
{
    // private readonly IEventBus _eventBus;

    public async Task ExecuteAsync(string symbol, decimal currentPrice, decimal sentimentScore, decimal volatility)
    {
        Console.WriteLine($"[SIGNAL] Analiz ediliyor: {symbol} | Fiyat: {currentPrice} | Duygu: {sentimentScore}");

        string decision = "Hold";
        decimal confidence = 0;

        // --- HİBRİT KARAR MATRİSİ ---
        // Kural 1: Haber çok pozitif (>0.8) VE Volatilite düşükse -> Güçlü Al
        if (sentimentScore > 0.8m && volatility < 0.02m)
        {
            decision = "StrongBuy";
            confidence = 0.95m;
        }
        // Kural 2: Haber negatif (< -0.5) VE Fiyat düşüyorsa -> Sat
        else if (sentimentScore < -0.5m)
        {
            decision = "Sell";
            confidence = 0.85m;
        }

        if (decision != "Hold")
        {
            var signalEvent = new SignalGeneratedEvent
            {
                Symbol = symbol,
                SignalType = decision,
                ConfidenceScore = confidence,
                TargetPrice = currentPrice * (decision.Contains("Buy") ? 1.05m : 0.95m),
                Reason = $"Duygu Skoru: {sentimentScore} ve Volatilite: {volatility} bazlı sinyal.",
                CorrelationId = Guid.NewGuid().ToString(),
                SourceService = "SignalGenerationEngine"
            };

            Console.WriteLine($"[SIGNAL] SINYAL ÜRETİLDİ: {decision} ({confidence:P0})");
            // await _eventBus.PublishAsync(signalEvent);
        }

        await Task.CompletedTask;
    }
}