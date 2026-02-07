using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// İşlem geçmişi ve istatistik yönetimi
/// </summary>
public class TradeHistoryService
{
    private readonly ILogger<TradeHistoryService> _logger;
    private static readonly ConcurrentDictionary<int, TradeRecord> _trades = new();
    private static int _nextId = 1;

    public TradeHistoryService(ILogger<TradeHistoryService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Yeni trade kaydı ekle
    /// </summary>
    public void AddTrade(TradeRecord trade)
    {
        trade.Id = _nextId++;
        _trades[trade.Id] = trade;
        
        _logger.LogInformation("Trade recorded: {Symbol} {Side}, PnL: ${PnL:+0.00;-0.00} ({Percent:+0.00;-0.00}%)", 
            trade.Symbol, trade.Side, trade.RealizedPnL, trade.RealizedPnLPercent);
    }

    /// <summary>
    /// Kullanıcının tüm trade'lerini al
    /// </summary>
    public List<TradeRecord> GetTrades(string userId)
    {
        return _trades.Values
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.ClosedAt)
            .ToList();
    }

    /// <summary>
    /// Son N trade'i al
    /// </summary>
    public List<TradeRecord> GetRecentTrades(string userId, int count = 20)
    {
        return GetTrades(userId).Take(count).ToList();
    }

    /// <summary>
    /// FAZ 10 (F.3): Bugün (UTC günü) kapanan işlemlerdeki gerçekleşen zararın toplam büyüklüğü (USDT, pozitif).
    /// Günlük zarar limiti kontrolünde kullanılır; sadece zarar eden işlemler (RealizedPnL &lt; 0) sayılır.
    /// Tarih karşılaştırması UTC üzerinden yapılır (ClosedAt UTC kabul edilir).
    /// </summary>
    public decimal GetTodayRealizedLossMagnitude(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return 0;
        var todayUtc = DateTime.UtcNow.Date;
        return _trades.Values
            .Where(t => t.UserId == userId && t.ClosedAt.Date == todayUtc && t.RealizedPnL < 0)
            .Sum(t => -t.RealizedPnL);
    }

    /// <summary>
    /// FAZ 9 (F.6): Bu sembolde son X dakika içinde kapanan işlem var mı? Cooling-off kontrolü için.
    /// </summary>
    public bool HasClosedTradeForSymbolInLastMinutes(string userId, string symbol, int minutes)
    {
        if (minutes <= 0 || string.IsNullOrWhiteSpace(symbol)) return false;
        var cutoff = DateTime.UtcNow.AddMinutes(-minutes);
        return _trades.Values
            .Any(t => t.UserId == userId && string.Equals(t.Symbol, symbol.Trim(), StringComparison.OrdinalIgnoreCase) && t.ClosedAt >= cutoff);
    }

    /// <summary>
    /// Trade istatistikleri
    /// </summary>
    public TradeStats GetStats(string userId)
    {
        var trades = GetTrades(userId);
        
        if (!trades.Any())
        {
            return new TradeStats();
        }

        var winners = trades.Where(t => t.IsWinner).ToList();
        var losers = trades.Where(t => !t.IsWinner).ToList();

        // WinRate her zaman 0-100 aralığında; frontend ek * 100 yapmamalı (TRADINGBOT rapor B.5, C.10).
        decimal winRatePct = 0;
        if (trades.Count > 0)
        {
            winRatePct = (decimal)winners.Count / trades.Count * 100;
            if (winRatePct < 0) winRatePct = 0;
            if (winRatePct > 100) winRatePct = 100;
        }

        return new TradeStats
        {
            TotalTrades = trades.Count,
            WinningTrades = winners.Count,
            LosingTrades = losers.Count,
            WinRate = winRatePct,
            TotalPnL = trades.Sum(t => t.RealizedPnL),
            TotalProfit = winners.Sum(t => t.RealizedPnL),
            TotalLoss = losers.Sum(t => t.RealizedPnL),
            AveragePnL = trades.Average(t => t.RealizedPnL),
            BestTrade = trades.MaxBy(t => t.RealizedPnL)?.RealizedPnL ?? 0,
            WorstTrade = trades.MinBy(t => t.RealizedPnL)?.RealizedPnL ?? 0,
            AverageDuration = TimeSpan.FromTicks((long)trades.Average(t => t.Duration.Ticks)),
            TotalCommission = trades.Sum(t => t.Commission)
        };
    }
}

/// <summary>
/// Trade istatistikleri
/// </summary>
public class TradeStats
{
    public int TotalTrades { get; set; }
    public int WinningTrades { get; set; }
    public int LosingTrades { get; set; }
    public decimal WinRate { get; set; }
    public decimal TotalPnL { get; set; }
    /// <summary>Kazanılan işlemlerin toplam kârı (pozitif)</summary>
    public decimal TotalProfit { get; set; }
    /// <summary>Kaybedilen işlemlerin toplam zararı (negatif)</summary>
    public decimal TotalLoss { get; set; }
    public decimal AveragePnL { get; set; }
    public decimal BestTrade { get; set; }
    public decimal WorstTrade { get; set; }
    public TimeSpan AverageDuration { get; set; }
    public decimal TotalCommission { get; set; }
}
