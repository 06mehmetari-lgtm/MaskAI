namespace MaskAL.Domain.Market.Domain.MarketAnomaly.Services
{
    public class AnomalyDetectionResult
    {
        public bool IsActionRequired { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class MarketAnomalyDetector
    {
        /// <summary>
        /// Basit flash crash detection: fiyat %5'ten fazla düşerse
        /// </summary>
        public AnomalyDetectionResult DetectFlashCrash(string symbol, decimal currentPrice, decimal previousPrice)
        {
            if (previousPrice <= 0) return new AnomalyDetectionResult { IsActionRequired = false };

            var changePercent = (previousPrice - currentPrice) / previousPrice * 100;

            return new AnomalyDetectionResult
            {
                IsActionRequired = changePercent >= 5,
                Reason = changePercent >= 5 ? $"Flash crash detected for {symbol}: {changePercent:F2}%" : string.Empty
            };
        }
    }
}
