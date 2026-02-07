using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Alım/satım, kademe, SL/TP/trailing ve atlama olayları için merkezi log. Log sayfası bu servisten okur.
/// </summary>
public class TradingLogService
{
    private readonly ILogger<TradingLogService> _logger;
    private static readonly ConcurrentDictionary<long, TradingLogEntry> _entries = new();
    private static long _nextId;
    private static readonly object _trimLock = new object();
    private const int MaxEntries = 50_000;

    public TradingLogService(ILogger<TradingLogService> logger)
    {
        _logger = logger;
    }

    /// <summary>Yeni log kaydı ekler (thread-safe).</summary>
    public void AddEntry(TradingLogEntry entry)
    {
        if (entry == null) return;
        try
        {
            entry.Id = Interlocked.Increment(ref _nextId);
            entry.TimestampUtc = entry.TimestampUtc.Kind == DateTimeKind.Utc ? entry.TimestampUtc : entry.TimestampUtc.ToUniversalTime();
            _entries[entry.Id] = entry;
            TrimIfNeeded();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "TradingLogService AddEntry failed.");
        }
    }

    /// <summary>Filtreleyerek sayfalanmış kayıtları döndürür (en yeni başta).</summary>
    public List<TradingLogEntry> GetEntries(string userId, DateTime? fromUtc, DateTime? toUtc, string? eventType, string? symbol, int skip, int take)
    {
        if (string.IsNullOrWhiteSpace(userId)) return new List<TradingLogEntry>();
        var query = _entries.Values.AsEnumerable()
            .Where(e => e.UserId == userId);

        if (fromUtc.HasValue)
            query = query.Where(e => e.TimestampUtc >= fromUtc.Value);
        if (toUtc.HasValue)
            query = query.Where(e => e.TimestampUtc <= toUtc.Value);
        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(e => string.Equals(e.EventType, eventType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(symbol))
            query = query.Where(e => string.Equals(e.Symbol, symbol.Trim(), StringComparison.OrdinalIgnoreCase));

        return query
            .OrderByDescending(e => e.TimestampUtc)
            .ThenByDescending(e => e.Id)
            .Skip(skip)
            .Take(Math.Min(take, 500))
            .ToList();
    }

    /// <summary>Kullanıcının log kayıtlarındaki benzersiz sembol listesi (alım/satım yapılan coinler, mükerrersiz).</summary>
    public List<string> GetUniqueSymbols(string userId, DateTime? fromUtc = null, DateTime? toUtc = null)
    {
        if (string.IsNullOrWhiteSpace(userId)) return new List<string>();
        var query = _entries.Values.AsEnumerable()
            .Where(e => e.UserId == userId && !string.IsNullOrWhiteSpace(e.Symbol));
        if (fromUtc.HasValue)
            query = query.Where(e => e.TimestampUtc >= fromUtc.Value);
        if (toUtc.HasValue)
            query = query.Where(e => e.TimestampUtc <= toUtc.Value);
        return query
            .Select(e => e.Symbol!.Trim().ToUpperInvariant())
            .Distinct()
            .OrderBy(s => s)
            .ToList();
    }

    /// <summary>Filtreye uyan toplam kayıt sayısı.</summary>
    public int GetCount(string userId, DateTime? fromUtc, DateTime? toUtc, string? eventType, string? symbol)
    {
        if (string.IsNullOrWhiteSpace(userId)) return 0;
        var query = _entries.Values.AsEnumerable()
            .Where(e => e.UserId == userId);
        if (fromUtc.HasValue)
            query = query.Where(e => e.TimestampUtc >= fromUtc.Value);
        if (toUtc.HasValue)
            query = query.Where(e => e.TimestampUtc <= toUtc.Value);
        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(e => string.Equals(e.EventType, eventType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(symbol))
            query = query.Where(e => string.Equals(e.Symbol, symbol.Trim(), StringComparison.OrdinalIgnoreCase));
        return query.Count();
    }

    private static void TrimIfNeeded()
    {
        if (_entries.Count <= MaxEntries) return;
        lock (_trimLock)
        {
            if (_entries.Count <= MaxEntries) return;
            var toRemove = _entries.Values
                .OrderBy(e => e.TimestampUtc)
                .ThenBy(e => e.Id)
                .Take(_entries.Count - MaxEntries)
                .Select(e => e.Id)
                .ToList();
            foreach (var id in toRemove)
                _entries.TryRemove(id, out _);
        }
    }
}
