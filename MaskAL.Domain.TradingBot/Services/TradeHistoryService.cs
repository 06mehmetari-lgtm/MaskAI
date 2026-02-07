using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Institutional-grade trade history and audit trail: deterministic storage, explainability, analytics (Phases 9, 10).
/// </summary>
/// <remarks>Thread-safe; backward compatible with Portfolio, OrderExecutor, PositionService, TradingBotController.</remarks>
public class TradeHistoryService
{
    private readonly ILogger<TradeHistoryService> _logger;
    private static readonly ConcurrentDictionary<int, TradeRecord> _trades = new();
    private static int _nextId = 0;
    private static readonly object _writeLock = new object();
    private static readonly List<AuditEntry> _auditLog = new List<AuditEntry>();
    private const int MaxTrades = 100_000;
    private const int MaxAuditEntries = 50_000;

    public TradeHistoryService(ILogger<TradeHistoryService> logger)
    {
        _logger = logger;
    }

    #region Public API (signatures unchanged)

    /// <summary>Yeni trade kaydı ekler ve PositionClosed audit kaydı yazar.</summary>
    public void AddTrade(TradeRecord trade)
    {
        if (trade == null) return;
        try
        {
            lock (_writeLock)
            {
                trade.Id = Interlocked.Increment(ref _nextId);
                _trades[trade.Id] = trade;
                AddHistoryRecord(BuildAuditEvent("PositionClosed", trade.UserId, trade.Symbol, trade.EntryPrice, trade.ExitPrice, trade.Quantity, trade.RealizedPnL, trade.RealizedPnLPercent, trade.Commission, trade.ClosedAt, trade.CloseReason, null, null, null, null));
                SafeTrimHistory();
            }
            SafeLogHistory(LogLevel.Information, "Trade recorded: {Symbol} {Side}, PnL: ${PnL:+0.00;-0.00} ({Percent:+0.00;-0.00}%)", trade.Symbol, trade.Side, trade.RealizedPnL, trade.RealizedPnLPercent);
        }
        catch (Exception ex)
        {
            SafeLogHistory(LogLevel.Error, ex, "AddTrade failed for {Symbol}", trade.Symbol);
        }
    }

    /// <summary>Kullanıcının tüm trade'lerini ClosedAt'a göre azalan sırada döndürür.</summary>
    public List<TradeRecord> GetTrades(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return new List<TradeRecord>();
        return _trades.Values
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.ClosedAt)
            .ToList();
    }

    /// <summary>Son N trade'i döndürür.</summary>
    public List<TradeRecord> GetRecentTrades(string userId, int count = 20)
    {
        return GetTrades(userId).Take(count).ToList();
    }

    /// <summary>FAZ 10 (F.3): Bugün (UTC) kapanan işlemlerdeki gerçekleşen zararın toplam büyüklüğü (USDT, pozitif).</summary>
    public decimal GetTodayRealizedLossMagnitude(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return 0;
        var todayUtc = DateTime.UtcNow.Date;
        return _trades.Values
            .Where(t => t.UserId == userId && t.ClosedAt.Date == todayUtc && t.RealizedPnL < 0)
            .Sum(t => -t.RealizedPnL);
    }

    /// <summary>FAZ 9 (F.6): Bu sembolde son X dakika içinde kapanan işlem var mı?</summary>
    public bool HasClosedTradeForSymbolInLastMinutes(string userId, string symbol, int minutes)
    {
        if (minutes <= 0 || string.IsNullOrWhiteSpace(symbol)) return false;
        var cutoff = DateTime.UtcNow.AddMinutes(-minutes);
        return _trades.Values
            .Any(t => t.UserId == userId && string.Equals(t.Symbol, symbol.Trim(), StringComparison.OrdinalIgnoreCase) && t.ClosedAt >= cutoff);
    }

    /// <summary>Trade istatistikleri; win rate, PnL, streak ve drawdown dahil.</summary>
    public TradeStats GetStats(string userId)
    {
        var trades = GetTrades(userId);
        if (!trades.Any())
            return new TradeStats();

        var winners = trades.Where(t => t.IsWinner).ToList();
        var losers = trades.Where(t => !t.IsWinner).ToList();
        decimal winRatePct = (decimal)winners.Count / trades.Count * 100;
        winRatePct = Math.Clamp(winRatePct, 0, 100);

        decimal totalPnL = trades.Sum(t => t.RealizedPnL);
        decimal running = 0;
        decimal peak = 0;
        decimal maxDrawdown = 0;
        var chronological = trades.OrderBy(t => t.ClosedAt).ToList();
        foreach (var t in chronological)
        {
            running += t.RealizedPnL;
            if (running > peak) peak = running;
            decimal dd = peak - running;
            if (dd > maxDrawdown) maxDrawdown = dd;
        }

        int currentWinStreak = 0;
        int currentLossStreak = 0;
        foreach (var t in trades) { if (t.IsWinner) currentWinStreak++; else break; }
        foreach (var t in trades) { if (!t.IsWinner) currentLossStreak++; else break; }
        int maxWinStreak = 0;
        int maxLossStreak = 0;
        int w = 0, l = 0;
        foreach (var t in chronological)
        {
            if (t.IsWinner) { w++; l = 0; if (w > maxWinStreak) maxWinStreak = w; }
            else { l++; w = 0; if (l > maxLossStreak) maxLossStreak = l; }
        }

        return new TradeStats
        {
            TotalTrades = trades.Count,
            WinningTrades = winners.Count,
            LosingTrades = losers.Count,
            WinRate = winRatePct,
            TotalPnL = totalPnL,
            TotalProfit = winners.Sum(t => t.RealizedPnL),
            TotalLoss = losers.Sum(t => t.RealizedPnL),
            AveragePnL = trades.Average(t => t.RealizedPnL),
            BestTrade = trades.MaxBy(t => t.RealizedPnL)?.RealizedPnL ?? 0,
            WorstTrade = trades.MinBy(t => t.RealizedPnL)?.RealizedPnL ?? 0,
            AverageDuration = TimeSpan.FromTicks((long)trades.Average(t => t.Duration.Ticks)),
            TotalCommission = trades.Sum(t => t.Commission),
            MaxDrawdown = maxDrawdown,
            CurrentWinStreak = currentWinStreak,
            CurrentLossStreak = currentLossStreak,
            MaxWinStreak = maxWinStreak,
            MaxLossStreak = maxLossStreak
        };
    }

    #endregion

    #region Audit trail (private)

    private void AddHistoryRecord(AuditEntry entry)
    {
        try
        {
            _auditLog.Add(entry);
        }
        catch (Exception ex)
        {
            SafeLogHistory(LogLevel.Warning, ex, "AddHistoryRecord failed.");
        }
    }

    /// <summary>Computes realized PnL and PnL% from entry/exit/quantity/commission (institutional consistency).</summary>
    private static (decimal RealizedPnL, decimal RealizedPnLPercent) CalculatePnL(decimal entryPrice, decimal exitPrice, decimal quantity, decimal commission)
    {
        if (quantity <= 0 || entryPrice <= 0) return (0 - commission, 0);
        decimal gross = (exitPrice - entryPrice) * quantity;
        decimal net = gross - commission;
        decimal pct = entryPrice > 0 ? (net / (entryPrice * quantity)) * 100 : 0;
        return (net, pct);
    }

    private static AuditEntry BuildAuditEvent(string eventType, string userId, string symbol, decimal entryPrice, decimal exitPrice, decimal quantity, decimal realizedPnL, decimal realizedPnLPercent, decimal commission, DateTime timestampUtc, string closeReason, string? rating, decimal? score, decimal? confidenceScore, string? rationaleSummary)
    {
        return new AuditEntry
        {
            EventType = eventType,
            UserId = userId,
            Symbol = symbol,
            EntryPrice = entryPrice,
            ExitPrice = exitPrice,
            Quantity = quantity,
            RealizedPnL = realizedPnL,
            RealizedPnLPercent = realizedPnLPercent,
            Commission = commission,
            TimestampUtc = timestampUtc.Kind == DateTimeKind.Utc ? timestampUtc : timestampUtc.ToUniversalTime(),
            CloseReason = closeReason,
            Rating = rating,
            Score = score,
            ConfidenceScore = confidenceScore,
            RationaleSummary = rationaleSummary
        };
    }

    private static void SafeTrimHistory()
    {
        try
        {
            if (_trades.Count > MaxTrades)
            {
                var toRemove = _trades.Values.OrderBy(t => t.ClosedAt).Take(_trades.Count - MaxTrades).Select(t => t.Id).ToList();
                foreach (var id in toRemove)
                    _trades.TryRemove(id, out _);
            }
            if (_auditLog.Count > MaxAuditEntries)
            {
                _auditLog.RemoveRange(0, _auditLog.Count - MaxAuditEntries);
            }
        }
        catch (Exception)
        {
            // Do not throw; trimming is best-effort
        }
    }

    private void SafeLogHistory(LogLevel level, string message, params object?[] args)
    {
        try { _logger.Log(level, message, args); }
        catch { }
    }

    private void SafeLogHistory(LogLevel level, Exception? ex, string message, params object?[] args)
    {
        try
        {
            if (ex != null) _logger.Log(level, ex, message, args);
            else _logger.Log(level, message, args);
        }
        catch { }
    }

    #endregion

    #region Internal audit model (private)

    private sealed class AuditEntry
    {
        public string EventType { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public decimal EntryPrice { get; set; }
        public decimal ExitPrice { get; set; }
        public decimal Quantity { get; set; }
        public decimal RealizedPnL { get; set; }
        public decimal RealizedPnLPercent { get; set; }
        public decimal Commission { get; set; }
        public DateTime TimestampUtc { get; set; }
        public string CloseReason { get; set; } = string.Empty;
        public string? Rating { get; set; }
        public decimal? Score { get; set; }
        public decimal? ConfidenceScore { get; set; }
        public string? RationaleSummary { get; set; }
    }

    #endregion
}

/// <summary>Trade istatistikleri.</summary>
public class TradeStats
{
    public int TotalTrades { get; set; }
    public int WinningTrades { get; set; }
    public int LosingTrades { get; set; }
    public decimal WinRate { get; set; }
    public decimal TotalPnL { get; set; }
    /// <summary>Kazanılan işlemlerin toplam kârı (pozitif).</summary>
    public decimal TotalProfit { get; set; }
    /// <summary>Kaybedilen işlemlerin toplam zararı (negatif).</summary>
    public decimal TotalLoss { get; set; }
    public decimal AveragePnL { get; set; }
    public decimal BestTrade { get; set; }
    public decimal WorstTrade { get; set; }
    public TimeSpan AverageDuration { get; set; }
    public decimal TotalCommission { get; set; }
    /// <summary>Approximate max drawdown (peak-to-trough, USDT).</summary>
    public decimal MaxDrawdown { get; set; }
    /// <summary>Current consecutive winning trades.</summary>
    public int CurrentWinStreak { get; set; }
    /// <summary>Current consecutive losing trades.</summary>
    public int CurrentLossStreak { get; set; }
    /// <summary>Longest winning streak.</summary>
    public int MaxWinStreak { get; set; }
    /// <summary>Longest losing streak.</summary>
    public int MaxLossStreak { get; set; }
}
