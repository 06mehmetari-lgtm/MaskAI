using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Pozisyon yönetimi - In-memory (production'da DB olacak).
/// </summary>
/// <remarks>
/// FAZ 5 (rapor B.4, C.9): InitialStopLoss açılışta/kademe dolumunda atanır; trailing sadece kâr eşiğinden sonra ve StopLoss asla InitialStopLoss'un altına inmez.
/// </remarks>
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
    /// Yeni pozisyon aç (Rationale ve SL/TP ile). triggerSource: MANUAL | BOT_DISCOVERED | LADDER_FILL. FAZ 6: atrAtOpen kademe dolumunda SL/TP için saklanır.
    /// </summary>
    public Position OpenPosition(string userId, string symbol, decimal quantity, decimal entryPrice, string rationale, decimal sl, decimal tp, string triggerSource = "MANUAL", decimal atrAtOpen = 0)
    {
        // FAZ 5 (rapor B.4): Açılışta StopLoss = InitialStopLoss; trailing ileride bu değerin altına inmez. Fiyatlar borsa hassasiyetinde.
        decimal entryRounded = Math.Round(entryPrice, TradingBotConstants.PriceDecimalPlaces);
        decimal slRounded = sl > 0 ? Math.Round(sl, TradingBotConstants.PriceDecimalPlaces) : sl;
        decimal tpRounded = tp > 0 ? Math.Round(tp, TradingBotConstants.PriceDecimalPlaces) : tp;
        decimal atrRounded = atrAtOpen > 0 ? Math.Round(atrAtOpen, TradingBotConstants.PriceDecimalPlaces) : 0;
        var position = new Position
        {
            Id = _nextId++,
            UserId = userId,
            Symbol = symbol,
            Quantity = quantity,
            EntryPrice = entryRounded,
            CurrentPrice = entryRounded,
            InvestedAmount = quantity * entryRounded,
            CurrentValue = quantity * entryRounded,
            Rationale = rationale ?? string.Empty,
            StopLoss = slRounded,
            InitialStopLoss = slRounded,
            TakeProfit = tpRounded,
            LastPeakPrice = entryRounded,
            TrailingStopEnabled = true,
            Status = PositionStatus.OPEN,
            TriggerSource = triggerSource ?? "MANUAL",
            ATRAtOpen = atrRounded
        };

        _positions[position.Id] = position;
        _logger.LogInformation("Position opened: {Symbol} x{Qty} @ ${Price}. Rationale: {Rationale}", symbol, quantity, entryPrice, rationale);
        return position;
    }

    /// <summary>
    /// Pozisyonları risk kurallarına (SL, TP, Trailing Stop) göre denetler. FAZ 5: Trailing sadece unrealizedPercent ≥ TrailingActivationPercent iken; StopLoss = Max(newStop, InitialStopLoss).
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

                // 3. Trailing Stop (FAZ 5 — rapor B.4, C.9): Sadece kâr eşiğinden sonra; StopLoss asla InitialStopLoss'un altına inmez
                TryApplyTrailingStop(pos, price);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Risk update failed for {Symbol}", pos.Symbol);
            }
        }
    }

    /// <summary>
    /// FAZ 5 (B.4): Kâr eşiğini aşmışsa LastPeakPrice günceller ve StopLoss = Max(newStop, InitialStopLoss) uygular.
    /// Trailing sadece unrealizedPercent ≥ TrailingActivationPercent iken devreye girer; stop asla InitialStopLoss'un altına inmez.
    /// </summary>
    private void TryApplyTrailingStop(Position pos, decimal price)
    {
        if (!pos.TrailingStopEnabled || pos.EntryPrice <= 0)
            return;

        decimal unrealizedPercent = ((price - pos.EntryPrice) / pos.EntryPrice) * 100m;
        bool aboveActivation = unrealizedPercent >= TradingBotConstants.TrailingActivationPercent;

        if (aboveActivation && price > pos.LastPeakPrice)
            pos.LastPeakPrice = Math.Round(price, TradingBotConstants.PriceDecimalPlaces);

        if (!aboveActivation)
        {
            _logger.LogDebug("Trailing skipped for {Symbol}: unrealized {Pct:F2}% < activation {Act}%", pos.Symbol, unrealizedPercent, TradingBotConstants.TrailingActivationPercent);
            return;
        }

        decimal effectiveStop = TradingBotConstants.GetEffectiveTrailingStop(price, pos.InitialStopLoss);
        if (effectiveStop > pos.StopLoss)
        {
            pos.StopLoss = effectiveStop;
            _logger.LogInformation("Trailing Stop updated for {Symbol}: SL=${Stop} (floor InitialSL=${Floor})", pos.Symbol, pos.StopLoss, pos.InitialStopLoss);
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

    /// <summary>
    /// FAZ 10 (F.3): Açık pozisyonlardaki gerçekleşmemiş zararın toplam büyüklüğü (USDT, pozitif). Sadece UnrealizedPnL &lt; 0 olanlar dahil.
    /// Günlük zarar limiti hesabında kullanılır; fiyatlar güncel olmalı (UpdateAllPositionPricesAsync sonrası çağrılmalı).
    /// </summary>
    public decimal GetTotalUnrealizedLossMagnitude(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return 0;
        return GetOpenPositions(userId)
            .Where(p => p.UnrealizedPnL < 0)
            .Sum(p => -p.UnrealizedPnL);
    }
}
