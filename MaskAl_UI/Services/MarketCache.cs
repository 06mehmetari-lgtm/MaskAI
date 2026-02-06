using MaskAL.Domain.TradingBot.Models;

namespace MaskAl_UI.Services;

public class MarketCache
{
    private List<CoinAnalysis> _topAiCoins = new();
    private readonly object _lock = new();

    public DateTime LastAiScanTime { get; set; } = DateTime.MinValue;
    public int GlobalBullishCount { get; set; }
    public int GlobalBearishCount { get; set; }
    public int TotalMarketPairs { get; set; }
    public int ScannedCount { get; set; }

    public void UpdateAiCoins(List<CoinAnalysis> coins, int bullish = -1, int bearish = -1)
    {
        lock (_lock)
        {
            _topAiCoins = coins ?? new List<CoinAnalysis>();
            LastAiScanTime = DateTime.Now;
            if (bullish >= 0) GlobalBullishCount = bullish;
            if (bearish >= 0) GlobalBearishCount = bearish;
        }
    }

    public List<CoinAnalysis> GetTopAiCoins()
    {
        lock (_lock)
        {
            return _topAiCoins.ToList();
        }
    }
}
