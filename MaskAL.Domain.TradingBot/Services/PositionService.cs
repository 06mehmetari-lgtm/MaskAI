using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Institutional-grade position management engine: lifecycle, SL/TP, trailing stop, partial close support.
/// In-memory state; deterministic and safe under volatility (rapor B.4, Faz 5, 6, 10).
/// </summary>
/// <remarks>Phases 5, 10. Public API and data flow preserved for OrderExecutor, TradeHistoryService, Portfolio, TradingBackgroundService.</remarks>
public class PositionService
{
    private readonly ILogger<PositionService> _logger;
    private readonly IBinanceRestClient _binanceClient;
    private readonly TradingLogService _tradingLog;
    private static readonly ConcurrentDictionary<int, Position> _positions = new();
    private static int _nextId = 0;
    private static readonly object _updateLock = new object();

    private const decimal MaxReasonablePrice = 100_000_000m;
    private const decimal MinReasonablePrice = 0.00000001m;

    public PositionService(ILogger<PositionService> logger, IBinanceRestClient binanceClient, TradingLogService tradingLog)
    {
        _logger = logger;
        _binanceClient = binanceClient;
        _tradingLog = tradingLog ?? throw new ArgumentNullException(nameof(tradingLog));
    }

    #region Public API (signatures unchanged)

    /// <summary>
    /// Yeni pozisyon aç (Rationale ve SL/TP ile). triggerSource: MANUAL | BOT_DISCOVERED | LADDER_FILL. FAZ 6: atrAtOpen kademe dolumunda SL/TP için saklanır.
    /// </summary>
    public Position OpenPosition(string userId, string symbol, decimal quantity, decimal entryPrice, string rationale, decimal sl, decimal tp, string triggerSource = "MANUAL", decimal atrAtOpen = 0)
    {
        if (!ValidateNewPosition(userId, symbol, quantity, entryPrice, ref sl, ref tp))
        {
            _logger.LogWarning("OpenPosition validation failed: {Symbol} qty={Qty} entry={Entry}. Proceeding with sanitized SL/TP.", symbol, quantity, entryPrice);
        }

        decimal entryRounded = Math.Round(entryPrice, TradingBotConstants.PriceDecimalPlaces);
        decimal slRounded = sl > 0 ? Math.Round(sl, TradingBotConstants.PriceDecimalPlaces) : sl;
        decimal tpRounded = tp > 0 ? Math.Round(tp, TradingBotConstants.PriceDecimalPlaces) : tp;
        decimal atrRounded = atrAtOpen > 0 ? Math.Round(atrAtOpen, TradingBotConstants.PriceDecimalPlaces) : 0;

        var position = new Position
        {
            Id = Interlocked.Increment(ref _nextId),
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
            ATRAtOpen = atrRounded,
            LifecycleState = "Open",
            EntryStrategy = triggerSource == "LADDER_FILL" ? "OTE_Ladder" : (triggerSource == "BOT_DISCOVERED" ? "Market" : "Manual"),
            TrailingActivationPercent = TradingBotConstants.TrailingActivationPercent,
            TrailingStepPercent = TradingBotConstants.TrailingPercentBelowPeak
        };

        _positions[position.Id] = position;
        _logger.LogInformation("Position opened: {Symbol} x{Qty} @ ${Price}. Rationale: {Rationale}", symbol, quantity, entryPrice, rationale);
        return position;
    }

    /// <summary>
    /// Pozisyonları risk kurallarına (SL, TP, Trailing Stop) göre denetler. FAZ 5: Trailing sadece kâr eşiğinden sonra; Stop asla InitialStopLoss altına inmez.
    /// TP1 kısmi satış: price >= InitialTakeProfitPrice ve henüz kısmi satış yapılmadıysa onPartialTP1 çağrılır.
    /// </summary>
    public async Task UpdatePositionsRiskAsync(string userId, Action<Position, string> onTrigger, Action<Position, decimal, decimal>? onPartialTP1 = null)
    {
        var openPositions = GetOpenPositions(userId);
        foreach (var pos in openPositions)
        {
            try
            {
                if (!ValidatePosition(pos))
                {
                    _logger.LogDebug("Skipping risk update for invalid position Id={Id} {Symbol}.", pos.Id, pos.Symbol);
                    continue;
                }
                var price = await _binanceClient.GetPriceAsync(pos.Symbol).ConfigureAwait(false);
                if (!ValidatePrice(price))
                {
                    _logger.LogWarning("Invalid price for {Symbol}: {Price}. Skipping update.", pos.Symbol, price);
                    continue;
                }
                UpdatePositionPrice(pos.Id, price);

                Position? currentPos;
                lock (_updateLock)
                {
                    currentPos = _positions.TryGetValue(pos.Id, out var p) ? p : null;
                    if (currentPos == null || currentPos.Status != PositionStatus.OPEN) continue;

                    if (EvaluateStopLoss(currentPos, price))
                    {
                        currentPos.LifecycleState = "Stopped";
                        _tradingLog.AddEntry(new TradingLogEntry
                        {
                            TimestampUtc = DateTime.UtcNow,
                            UserId = currentPos.UserId,
                            EventType = "SL_TETIKLENDI",
                            Symbol = currentPos.Symbol,
                            Title = "SL tetiklendi: " + currentPos.Symbol,
                            Reason = "Fiyat SL seviyesine ulaştı. Satış emri verildi.",
                            Explanation = "Stop loss tetiklendi; pozisyon zarar kes ile kapatıldı. Fiyat (" + price + " USDT), stop loss seviyesinin (" + currentPos.StopLoss + " USDT) altına veya seviyeye düştü. Risk kuralı gereği tüm pozisyon satıldı. Bu işlem zararı sınırlamak için yapıldı; daha fazla düşüşte kayıp artardı.",
                            Price = price,
                            OldValueLabel = "SL=" + currentPos.StopLoss,
                            NewValueLabel = "Fiyat=" + price,
                            PositionId = currentPos.Id,
                            Quantity = currentPos.Quantity
                        });
                        onTrigger(currentPos, "STOP_LOSS");
                        continue;
                    }
                    if (onPartialTP1 != null && currentPos.InitialTakeProfitPrice > 0 && !currentPos.TP1PartialSoldAt.HasValue
                        && currentPos.PartialSellAtTP1Percent > 0 && price >= currentPos.InitialTakeProfitPrice)
                    {
                        decimal qtyToSell = Math.Round(currentPos.Quantity * currentPos.PartialSellAtTP1Percent, TradingBotConstants.QuantityDecimalPlaces);
                        if (qtyToSell > 0 && qtyToSell < currentPos.Quantity)
                        {
                            _tradingLog.AddEntry(new TradingLogEntry
                            {
                                TimestampUtc = DateTime.UtcNow,
                                UserId = currentPos.UserId,
                                EventType = "TP1_KISMI_TETIKLENDI",
                                Symbol = currentPos.Symbol,
                                Title = "TP1 kısmi tetiklendi: " + currentPos.Symbol,
                                Reason = "Fiyat >= InitialTakeProfitPrice. Kısmi satış tetikleniyor.",
                                Explanation = "İlk hedef (TP1) seviyesine ulaşıldı. Fiyat " + price + " USDT, TP1 = " + currentPos.InitialTakeProfitPrice + " USDT. Pozisyonun %" + (currentPos.PartialSellAtTP1Percent * 100) + " kadarı kısmi satış ile kâr realizasyonu için kapatılıyor; kalan miktar hedefe devam ediyor.",
                                Price = price,
                                Quantity = qtyToSell,
                                OldValueLabel = "TP1=" + currentPos.InitialTakeProfitPrice,
                                NewValueLabel = "Fiyat=" + price + " Kısmi%=" + (currentPos.PartialSellAtTP1Percent * 100)
                            });
                            onPartialTP1(currentPos, qtyToSell, price);
                            continue;
                        }
                    }
                    if (EvaluateTakeProfit(currentPos, price))
                    {
                        currentPos.LifecycleState = "Closed";
                        _tradingLog.AddEntry(new TradingLogEntry
                        {
                            TimestampUtc = DateTime.UtcNow,
                            UserId = currentPos.UserId,
                            EventType = "TP_TETIKLENDI",
                            Symbol = currentPos.Symbol,
                            Title = "TP tetiklendi: " + currentPos.Symbol,
                            Reason = "Fiyat TP seviyesine ulaştı. Satış emri verildi.",
                            Explanation = "Take profit (hedef) tetiklendi; pozisyon kârla kapandı. Fiyat (" + price + " USDT), take profit seviyesine (" + currentPos.TakeProfit + " USDT) ulaştı. Tüm pozisyon hedef fiyattan satıldı; kâr kilitlendi.",
                            Price = price,
                            OldValueLabel = "TP=" + currentPos.TakeProfit,
                            NewValueLabel = "Fiyat=" + price,
                            PositionId = currentPos.Id,
                            Quantity = currentPos.Quantity
                        });
                        onTrigger(currentPos, "TAKE_PROFIT");
                        continue;
                    }
                    UpdateTrailingStop(currentPos, price);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Risk update failed for {Symbol}", pos.Symbol);
            }
        }
    }

    /// <summary>Pozisyonu kapat.</summary>
    public void ClosePosition(int positionId)
    {
        ClosePositionSafely(positionId);
    }

    /// <summary>Kısmi satış: pozisyondan miktar düşer; bakiye/trade history OrderExecutor tarafında güncellenir. reason TP1_PARTIAL ise TP1PartialSoldAt set edilir.</summary>
    public void ReducePosition(int positionId, decimal quantitySold, decimal executedPrice, string reason)
    {
        if (quantitySold <= 0) return;
        lock (_updateLock)
        {
            if (!_positions.TryGetValue(positionId, out var pos)) return;
            if (pos.Quantity < quantitySold) return;
            pos.Quantity = Math.Round(pos.Quantity - quantitySold, TradingBotConstants.QuantityDecimalPlaces);
            pos.InvestedAmount = Math.Round(pos.Quantity * pos.EntryPrice, TradingBotConstants.PriceDecimalPlaces);
            pos.CurrentValue = Math.Round(pos.Quantity * pos.CurrentPrice, TradingBotConstants.PriceDecimalPlaces);
            UpdateUnrealizedPnL(pos);
            if (string.Equals(reason, "TP1_PARTIAL", StringComparison.OrdinalIgnoreCase))
                pos.TP1PartialSoldAt = DateTime.UtcNow;
            if (pos.Quantity <= 0)
            {
                pos.Status = PositionStatus.CLOSED;
                pos.LifecycleState = "Closed";
            }
            else
                pos.LifecycleState = "Partial";
            _logger.LogInformation("ReducePosition {Symbol}: sold {Qty}, remaining {Remaining}, reason={Reason}", pos.Symbol, quantitySold, pos.Quantity, reason);
        }
    }

    /// <summary>Kullanıcının açık pozisyonlarını al.</summary>
    public List<Position> GetOpenPositions(string userId)
    {
        return _positions.Values
            .Where(p => p.UserId == userId && p.Status == PositionStatus.OPEN)
            .ToList();
    }

    /// <summary>Kullanıcının belirli bir coindeki pozisyonunu al.</summary>
    public Position? GetPositionBySymbol(string userId, string symbol)
    {
        return _positions.Values
            .FirstOrDefault(p => p.UserId == userId && string.Equals(p.Symbol, symbol, StringComparison.OrdinalIgnoreCase) && p.Status == PositionStatus.OPEN);
    }

    /// <summary>İlk emir anında Trade Memory snapshot'ı alır; sadece bir kez doldurulur (akılda kalır).</summary>
    public void SetTradeSnapshotFromAnalysis(Position position, CoinAnalysis analysis)
    {
        if (position == null || analysis == null) return;
        if (position.SnapshotTakenAt.HasValue) return;
        lock (_updateLock)
        {
            if (position.SnapshotTakenAt.HasValue) return;
            position.SnapshotTakenAt = DateTime.UtcNow;
            position.InitialTakeProfitPrice = analysis.TakeProfit > 0 ? Math.Round(analysis.TakeProfit, TradingBotConstants.PriceDecimalPlaces) : position.TakeProfit;
            position.SnapshotTP2 = analysis.ProfitLadder != null && analysis.ProfitLadder.Count > 0 ? analysis.ProfitLadder[0] : position.InitialTakeProfitPrice;
            position.SnapshotTP3 = analysis.ProfitLadder != null && analysis.ProfitLadder.Count > 1 ? analysis.ProfitLadder[1] : position.SnapshotTP2;
            position.SnapshotRating = analysis.InstitutionalRating ?? "B";
            position.StopLossReason = "ATR";
            position.SnapshotHasBOS = analysis.HasBOS;
            position.SnapshotHasCHoCH = analysis.HasCHoCH;
            position.SnapshotHasFVG = analysis.HasFVG;
            position.SnapshotTrendDirection = analysis.RegimeType;
            position.TrailingActivationPointPercent = TradingBotConstants.TrailingActivationPercent;
            position.PartialSellAtTP1Percent = 0.30m;
            _tradingLog.AddEntry(new TradingLogEntry
            {
                TimestampUtc = DateTime.UtcNow,
                UserId = position.UserId,
                EventType = "TRADE_MEMORY_SNAPSHOT",
                Symbol = position.Symbol,
                Title = "Trade Memory snapshot: " + position.Symbol,
                Reason = "İlk emir hafızası alındı: InitialSL, InitialTP, Rating, BOS/CHoCH/FVG, TP1 kısmi %.",
                Explanation = "Trade Memory (ilk emir hafızası) kaydedildi. Bu değerler pozisyon boyunca 'akılda kalacak': İlk Stop Loss = " + position.InitialStopLoss + " USDT, İlk hedef (TP1) = " + position.InitialTakeProfitPrice + " USDT. Rating: " + position.SnapshotRating + ". TP1'de kısmi satış oranı: %" + (position.PartialSellAtTP1Percent * 100) + ". Sonraki taramalarda SL/TP aşağı çekilmeyecek; sadece yukarı güncellenebilecek.",
                Rating = position.SnapshotRating,
                Price = position.InitialStopLoss,
                Price2 = position.InitialTakeProfitPrice,
                OldValueLabel = "—",
                NewValueLabel = "SL=" + position.InitialStopLoss + " TP1=" + position.InitialTakeProfitPrice + " Rating=" + position.SnapshotRating,
                DetailJson = System.Text.Json.JsonSerializer.Serialize(new { position.InitialStopLoss, position.InitialTakeProfitPrice, position.SnapshotRating, position.PartialSellAtTP1Percent, position.SnapshotTrendDirection })
            });
            _logger.LogInformation("Trade Memory snapshot saved for {Symbol}: TP1={TP1}, Rating={Rating}, BOS={BOS}", position.Symbol, position.InitialTakeProfitPrice, position.SnapshotRating, position.SnapshotHasBOS);
        }
    }

    /// <summary>Sert düşüş (dump) tespiti: skor çöküşü + fiyat zararda ise true.</summary>
    public static bool DetectDumpCondition(Position pos, decimal currentPrice, CoinAnalysis analysis)
    {
        return DetectDumpCondition(pos, currentPrice, analysis, null);
    }

    /// <summary>Sert düşüş (dump) tespiti; opsiyonel order book pressure ile (Plan 3.4). Log analizine göre yumuşatıldı: min tutma süresi, daha düşük skor eşiği, RSI kuralı kapatılabilir.</summary>
    public static bool DetectDumpCondition(Position pos, decimal currentPrice, CoinAnalysis analysis, decimal? orderBookPressure)
    {
        if (pos == null || analysis == null) return false;

        var minHold = TimeSpan.FromMinutes(TradingBotConstants.EmergencyDumpMinHoldMinutes);
        if (DateTime.UtcNow - pos.OpenedAt < minHold)
            return false;

        decimal dropFromEntry = pos.EntryPrice > 0 ? (pos.EntryPrice - currentPrice) / pos.EntryPrice * 100 : 0;
        decimal scoreThreshold = TradingBotConstants.EmergencyDumpScoreThreshold;
        bool scoreCollapse = (analysis.Score < scoreThreshold) || string.Equals(analysis.InstitutionalRating, "C", StringComparison.OrdinalIgnoreCase);
        bool priceInLoss = currentPrice < pos.EntryPrice;
        bool bigDrop = dropFromEntry >= 3m;
        if (scoreCollapse && (priceInLoss || bigDrop)) return true;

        decimal rsiThreshold = TradingBotConstants.EmergencyDumpRsiThreshold;
        if (rsiThreshold > 0 && analysis.RSI > 0 && analysis.RSI < rsiThreshold && priceInLoss) return true;

        decimal pressureThreshold = TradingBotConstants.EmergencyDumpOrderBookPressureThreshold;
        if (orderBookPressure.HasValue && orderBookPressure.Value < pressureThreshold && priceInLoss) return true;
        return false;
    }

    /// <summary>Tüm açık pozisyonların fiyatlarını güncelle.</summary>
    public async Task UpdateAllPositionPricesAsync(string userId)
    {
        var openPositions = GetOpenPositions(userId);
        foreach (var position in openPositions)
        {
            try
            {
                if (!ValidatePosition(position)) continue;
                var currentPrice = await _binanceClient.GetPriceAsync(position.Symbol).ConfigureAwait(false);
                if (!ValidatePrice(currentPrice)) continue;
                UpdatePositionPrice(position.Id, currentPrice);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to update price for {Symbol}", position.Symbol);
            }
        }
    }

    /// <summary>Pozisyon fiyatını güncelle ve PnL hesapla.</summary>
    public void UpdatePositionPrice(int positionId, decimal currentPrice)
    {
        if (!ValidatePrice(currentPrice)) return;
        lock (_updateLock)
        {
            if (!_positions.TryGetValue(positionId, out var position)) return;
            if (position.Status != PositionStatus.OPEN) return;
            position.CurrentPrice = currentPrice;
            UpdateUnrealizedPnL(position);
        }
    }

    /// <summary>Toplam pozisyon değerini hesapla.</summary>
    public decimal GetTotalPositionValue(string userId)
    {
        return GetOpenPositions(userId).Sum(p => p.CurrentValue);
    }

    /// <summary>Toplam unrealized PnL.</summary>
    public decimal GetTotalUnrealizedPnL(string userId)
    {
        return GetOpenPositions(userId).Sum(p => p.UnrealizedPnL);
    }

    /// <summary>FAZ 10 (F.3): Açık pozisyonlardaki gerçekleşmemiş zararın toplam büyüklüğü (USDT, pozitif).</summary>
    public decimal GetTotalUnrealizedLossMagnitude(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return 0;
        return GetOpenPositions(userId)
            .Where(p => p.UnrealizedPnL < 0)
            .Sum(p => -p.UnrealizedPnL);
    }

    #endregion

    #region Validation (private)

    /// <summary>Validates new position inputs; sanitizes SL/TP for long (SL &lt; entry, TP &gt; entry). Returns false if sanitized.</summary>
    private bool ValidateNewPosition(string userId, string symbol, decimal quantity, decimal entryPrice, ref decimal sl, ref decimal tp)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(symbol))
            return false;
        if (quantity <= 0 || entryPrice <= 0)
            return false;
        bool valid = true;
        if (sl >= entryPrice && sl > 0) { sl = 0; valid = false; }
        if (tp <= entryPrice && tp > 0) { tp = 0; valid = false; }
        return valid;
    }

    /// <summary>Validates position state for updates: non-null, open, positive quantity and entry.</summary>
    private static bool ValidatePosition(Position? p)
    {
        if (p == null) return false;
        if (p.Status != PositionStatus.OPEN) return false;
        if (p.Quantity <= 0 || p.EntryPrice <= 0) return false;
        return true;
    }

    /// <summary>Rejects corrupted or extreme prices.</summary>
    private static bool ValidatePrice(decimal price)
    {
        if (price <= 0) return false;
        if (price < MinReasonablePrice || price > MaxReasonablePrice) return false;
        return true;
    }

    #endregion

    #region PnL & state (private)

    /// <summary>Recalculates CurrentValue, UnrealizedPnL, UnrealizedPnLPercent from CurrentPrice and Quantity.</summary>
    private static void UpdateUnrealizedPnL(Position position)
    {
        position.CurrentValue = position.Quantity * position.CurrentPrice;
        position.UnrealizedPnL = position.CurrentValue - position.InvestedAmount;
        position.UnrealizedPnLPercent = position.InvestedAmount > 0
            ? (position.UnrealizedPnL / position.InvestedAmount) * 100
            : 0;
    }

    /// <summary>Returns true if stop loss is hit (long: price &lt;= StopLoss).</summary>
    private static bool EvaluateStopLoss(Position pos, decimal price)
    {
        if (pos.StopLoss <= 0) return false;
        return price <= pos.StopLoss;
    }

    /// <summary>Returns true if take profit is hit (long: price &gt;= TakeProfit).</summary>
    private static bool EvaluateTakeProfit(Position pos, decimal price)
    {
        if (pos.TakeProfit <= 0) return false;
        return price >= pos.TakeProfit;
    }

    /// <summary>FAZ 5: Trailing only after profit threshold; stop only moves up; never below InitialStopLoss.</summary>
    private void UpdateTrailingStop(Position pos, decimal price)
    {
        if (!pos.TrailingStopEnabled || pos.EntryPrice <= 0) return;

        decimal unrealizedPercent = ((price - pos.EntryPrice) / pos.EntryPrice) * 100m;
        decimal activationThreshold = pos.TrailingActivationPercent > 0 ? pos.TrailingActivationPercent : TradingBotConstants.TrailingActivationPercent;
        bool aboveActivation = unrealizedPercent >= activationThreshold;

        if (aboveActivation && price > pos.LastPeakPrice)
        {
            pos.LastPeakPrice = Math.Round(price, TradingBotConstants.PriceDecimalPlaces);
        }

        if (!aboveActivation)
        {
            _logger.LogDebug("Trailing skipped for {Symbol}: unrealized {Pct:F2}% < activation {Act}%", pos.Symbol, unrealizedPercent, activationThreshold);
            return;
        }

        decimal effectiveStop = TradingBotConstants.GetEffectiveTrailingStop(price, pos.InitialStopLoss);
        const decimal MinTrailingMovePct = 0.002m;
        bool meaningfulMove = pos.StopLoss <= 0 || (effectiveStop - pos.StopLoss) >= pos.StopLoss * MinTrailingMovePct;
        if (effectiveStop > pos.StopLoss && meaningfulMove)
        {
            decimal oldSL = pos.StopLoss;
            pos.StopLoss = effectiveStop;
            pos.LastTrailingUpdateAt = DateTime.UtcNow;
            _tradingLog.AddEntry(new TradingLogEntry
            {
                TimestampUtc = DateTime.UtcNow,
                UserId = pos.UserId,
                EventType = "TRAILING_GUNCELLEME",
                Symbol = pos.Symbol,
                Title = "Trailing güncelleme: " + pos.Symbol,
                Reason = "Kâr eşiği aşıldı; trailing stop yukarı çekildi. Floor = InitialStopLoss.",
                Explanation = "Trailing stop (kâr koruma) güncellendi. Fiyat yükseldiği için stop loss yukarı çekildi: Eski SL " + oldSL + " → Yeni SL " + pos.StopLoss + " USDT. Mevcut fiyat: " + price + " USDT. Gerçekleşmemiş kâr %" + unrealizedPercent.ToString("F2") + "; kâr eşiği %" + activationThreshold + " aşıldığı için trailing aktif. Stop asla InitialStopLoss altına inmez.",
                Price = price,
                OldValue = oldSL,
                NewValue = pos.StopLoss,
                OldValueLabel = "SL=" + oldSL,
                NewValueLabel = "SL=" + pos.StopLoss,
                CalculationSummary = "Unrealized%=" + unrealizedPercent.ToString("F2") + "%, Activation%=" + activationThreshold
            });
            _logger.LogInformation("Trailing Stop updated for {Symbol}: SL=${Stop} (floor InitialSL=${Floor})", pos.Symbol, pos.StopLoss, pos.InitialStopLoss);
        }
    }

    /// <summary>Applies a partial close: reduces Quantity and InvestedAmount by closePercent; adds to RealizedPnL.</summary>
    private void ApplyPartialClose(Position pos, decimal closePercent, decimal realizedPnL)
    {
        if (pos == null || closePercent <= 0 || closePercent > 100) return;
        if (pos.Quantity <= 0) return;
        decimal factor = closePercent / 100m;
        decimal qtyToClose = Math.Round(pos.Quantity * factor, TradingBotConstants.QuantityDecimalPlaces);
        if (qtyToClose <= 0) return;
        pos.Quantity -= qtyToClose;
        pos.InvestedAmount = pos.Quantity * pos.EntryPrice;
        pos.RealizedPnL += realizedPnL;
        pos.CurrentValue = pos.Quantity * pos.CurrentPrice;
        UpdateUnrealizedPnL(pos);
        if (pos.Quantity <= 0)
            pos.LifecycleState = "Closed";
        else
            pos.LifecycleState = "Partial";
        _logger.LogInformation("Partial close {Symbol}: {Pct}% closed, RealizedPnL += {PnL}, RemainingQty={Qty}", pos.Symbol, closePercent, realizedPnL, pos.Quantity);
    }

    /// <summary>Closes position by id; sets Status and LifecycleState. Never throws.</summary>
    private void ClosePositionSafely(int positionId)
    {
        try
        {
            lock (_updateLock)
            {
                if (!_positions.TryGetValue(positionId, out var position)) return;
                position.Status = PositionStatus.CLOSED;
                position.LifecycleState = "Closed";
                _logger.LogInformation("Position closed: {Symbol}, PnL: ${PnL:+0.00;-0.00}", position.Symbol, position.UnrealizedPnL);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ClosePosition failed for Id={Id}.", positionId);
        }
    }

    #endregion
}
