using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot.Interfaces;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Pozisyon yönetimi - In-memory (production'da DB olacak)
/// </summary>
public class PositionService
{
    private readonly ILogger<PositionService> _logger;
    private readonly IBinanceRestClient _binanceClient;
    private static readonly ConcurrentDictionary<int, Position> _positions = new();
    private static int _nextId = 1;

    public PositionService(ILogger<PositionService> logger, IBinanceRestClient binanceClient)
    {
        _logger = logger;
        _binanceClient = binanceClient;
    }

    /// <summary>
    /// Yeni pozisyon aç (Rationale ve SL/TP ile). triggerSource: MANUAL | BOT_DISCOVERED
    /// </summary>
    public Position OpenPosition(string userId, string symbol, decimal quantity, decimal entryPrice, string rationale, decimal sl, decimal tp, string triggerSource = "MANUAL")
    {
        var position = new Position
        {
            Id = _nextId++,
            UserId = userId,
            Symbol = symbol,
            Quantity = quantity,
            EntryPrice = entryPrice,
            CurrentPrice = entryPrice,
            InvestedAmount = quantity * entryPrice,
            CurrentValue = quantity * entryPrice,
            Rationale = rationale,
            StopLoss = sl,
            TakeProfit = tp,
            LastPeakPrice = entryPrice,
            TrailingStopEnabled = true,
            Status = PositionStatus.OPEN,
            TriggerSource = triggerSource ?? "MANUAL"
        };

        _positions[position.Id] = position;
        _logger.LogInformation("Position opened: {Symbol} x{Qty} @ ${Price}. Rationale: {Rationale}", symbol, quantity, entryPrice, rationale);
        return position;
    }

    /// <summary>
    /// Pozisyonları risk kurallarına (Trailing Stop, SL, TP) göre denetle
    /// </summary>
    public async Task UpdatePositionsRiskAsync(string userId, Action<Position, string> onTrigger)
    {
        var openPositions = GetOpenPositions(userId);
        foreach (var pos in openPositions)
        {
            try
            {
                var price = await _binanceClient.GetPriceAsync(pos.Symbol);
                UpdatePositionPrice(pos.Id, price);

                // 1. Stop Loss Kontrolü (sadece SL tanımlıysa – 0 ise atlama, erken kapanmayı önler)
                if (pos.StopLoss > 0 && price <= pos.StopLoss)
                {
                    onTrigger(pos, "STOP_LOSS");
                    continue;
                }

                // 2. Take Profit Kontrolü (sadece TP tanımlıysa – 0 ise atlama)
                if (pos.TakeProfit > 0 && price >= pos.TakeProfit)
                {
                    onTrigger(pos, "TAKE_PROFIT");
                    continue;
                }

                // 3. Trailing Stop Yönetimi
                if (pos.TrailingStopEnabled && price > pos.LastPeakPrice)
                {
                    pos.LastPeakPrice = price;
                    // Fiyat yükseldikçe stopu ATR kadar aşağıdan takip ettir (Örn: Girişin üstüne taşı)
                    decimal newStop = price * 0.985m; // %1.5 trailing proxy
                    if (newStop > pos.StopLoss)
                    {
                        pos.StopLoss = newStop;
                        _logger.LogInformation("Trailing Stop updated for {Symbol}: ${Price}", pos.Symbol, newStop);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Risk update failed for {Symbol}", pos.Symbol);
            }
        }
    }

    /// <summary>
    /// Pozisyonu kapat
    /// </summary>
    public void ClosePosition(int positionId)
    {
        if (_positions.TryGetValue(positionId, out var position))
        {
            position.Status = PositionStatus.CLOSED;
            _logger.LogInformation("Position closed: {Symbol}, PnL: ${PnL:+0.00;-0.00}", 
                position.Symbol, position.UnrealizedPnL);
        }
    }

    /// <summary>
    /// Kullanıcının açık pozisyonlarını al
    /// </summary>
    public List<Position> GetOpenPositions(string userId)
    {
        return _positions.Values
            .Where(p => p.UserId == userId && p.Status == PositionStatus.OPEN)
            .ToList();
    }

    /// <summary>
    /// Kullanıcının belirli bir coindeki pozisyonunu al
    /// </summary>
    public Position? GetPositionBySymbol(string userId, string symbol)
    {
        return _positions.Values
            .FirstOrDefault(p => p.UserId == userId && p.Symbol == symbol && p.Status == PositionStatus.OPEN);
    }

    /// <summary>
    /// Tüm açık pozisyonların fiyatlarını güncelle
    /// </summary>
    public async Task UpdateAllPositionPricesAsync(string userId)
    {
        var openPositions = GetOpenPositions(userId);
        
        foreach (var position in openPositions)
        {
            try
            {
                var currentPrice = await _binanceClient.GetPriceAsync(position.Symbol);
                UpdatePositionPrice(position.Id, currentPrice);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to update price for {Symbol}", position.Symbol);
            }
        }
    }

    /// <summary>
    /// Pozisyon fiyatını güncelle ve PnL hesapla
    /// </summary>
    public void UpdatePositionPrice(int positionId, decimal currentPrice)
    {
        if (!_positions.TryGetValue(positionId, out var position))
            return;

        position.CurrentPrice = currentPrice;
        position.CurrentValue = position.Quantity * currentPrice;
        position.UnrealizedPnL = position.CurrentValue - position.InvestedAmount;
        position.UnrealizedPnLPercent = position.InvestedAmount > 0 
            ? (position.UnrealizedPnL / position.InvestedAmount) * 100 
            : 0;
    }

    /// <summary>
    /// Toplam pozisyon değerini hesapla
    /// </summary>
    public decimal GetTotalPositionValue(string userId)
    {
        return GetOpenPositions(userId).Sum(p => p.CurrentValue);
    }

    /// <summary>
    /// Toplam unrealized PnL
    /// </summary>
    public decimal GetTotalUnrealizedPnL(string userId)
    {
        return GetOpenPositions(userId).Sum(p => p.UnrealizedPnL);
    }
}
