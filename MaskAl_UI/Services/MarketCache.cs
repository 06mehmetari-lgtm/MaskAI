using MaskAL.Domain.TradingBot.Models;

namespace MaskAl_UI.Services;

public class MarketCache
{
    private List<CoinAnalysis> _topAiCoins = new();
    private readonly object _lock = new();

    public DateTime LastAiScanTime { get; set; } = DateTime.MinValue;

    public void UpdateAiCoins(List<CoinAnalysis> coins)
    {
        lock (_lock)
        {
            _topAiCoins = coins ?? new List<CoinAnalysis>();
            LastAiScanTime = DateTime.Now;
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
