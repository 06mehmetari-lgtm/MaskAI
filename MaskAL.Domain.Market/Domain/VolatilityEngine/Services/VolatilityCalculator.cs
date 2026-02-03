using System;
using System.Collections.Generic;
using System.Linq;
using MaskAL.Domain.Market.Domain.VolatilityEngine.ValueObjects;

namespace MaskAL.Domain.Market.Domain.VolatilityEngine.Services;

/// <summary>
/// Fiyat hareketlerinden istatistiksel oynaklık hesaplayan Domain Servisi.
/// </summary>
public class VolatilityCalculationService
{
    /// <summary>
    /// Verilen fiyat listesi üzerinden Standart Sapma hesaplayarak volatilite skorunu döner.
    /// Hesaplama Formülü: $$ \sigma = \sqrt{\frac{1}{N} \sum_{i=1}^{N} (x_i - \mu)^2} $$
    /// </summary>
    public VolatilityMetric CalculateStandardDeviation(string symbol, IEnumerable<decimal> prices, TimeSpan period)
    {
        var priceList = prices.ToList();
        if (priceList.Count < 2)
            return new VolatilityMetric { Symbol = symbol, VolatilityScore = 0, TimeFrame = period };

        // 1. Ortalama ($\mu$) hesapla
        decimal avg = priceList.Average();

        // 2. Farkların karelerinin toplamını hesapla
        decimal sumOfSquares = priceList.Sum(p => (p - avg) * (p - avg));

        // 3. Varyans ve Standart Sapma ($σ$)
        decimal variance = sumOfSquares / priceList.Count;
        decimal standardDeviation = (decimal)Math.Sqrt((double)variance);

        return new VolatilityMetric
        {
            Symbol = symbol,
            VolatilityScore = standardDeviation,
            TimeFrame = period,
            CalculationMethod = "StandardDeviation"
        };
    }
}