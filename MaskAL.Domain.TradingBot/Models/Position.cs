namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Institutional-grade trade position model: open positions with SL/TP, trailing stop, and laddered execution (rapor B.4).
/// </summary>
/// <remarks>
/// FAZ 5: InitialStopLoss set at open or ladder fill; trailing only raises StopLoss above InitialStopLoss.
/// Phases 5, 6: PositionService, OrderExecutor, Portfolio, TradeHistoryService depend on this model.
/// </remarks>
public class Position
{
    #region Identity & core (do not remove or rename)

    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public decimal UnrealizedPnL { get; set; }
    public decimal UnrealizedPnLPercent { get; set; }
    public decimal InvestedAmount { get; set; }
    public decimal CurrentValue { get; set; }
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public PositionStatus Status { get; set; } = PositionStatus.OPEN;

    #endregion

    #region Rationale & SL/TP (do not remove or rename)

    /// <summary>Robotun bu işlemi açma gerekçesi (SMC/Formasyon).</summary>
    public string Rationale { get; set; } = string.Empty;
    /// <summary>Dinamik zarar durdur; trailing ile yukarı çekilebilir.</summary>
    public decimal StopLoss { get; set; }
    /// <summary>Orijinal SL; trailing asla bu değerin altına inmez (Faz 5, rapor B.4).</summary>
    public decimal InitialStopLoss { get; set; }
    /// <summary>Dinamik kâr al hedefi.</summary>
    public decimal TakeProfit { get; set; }
    /// <summary>İz süren stop aktif mi?</summary>
    public bool TrailingStopEnabled { get; set; }
    /// <summary>Trailing takibi için görülen en yüksek fiyat.</summary>
    public decimal LastPeakPrice { get; set; }
    /// <summary>İşlem güven skoru (Scanner R²).</summary>
    public double R2 { get; set; }
    /// <summary>MANUAL, BOT_DISCOVERED, LADDER_FILL.</summary>
    public string TriggerSource { get; set; } = "MANUAL";
    /// <summary>FAZ 6: Açılışta/kademe dolumunda kullanılan ATR; 0 ise fallback.</summary>
    public decimal ATRAtOpen { get; set; }

    #endregion

    #region Institutional trade state (additive)

    /// <summary>Entry strategy: Market, OTE_Ladder, Manual.</summary>
    public string EntryStrategy { get; set; } = "Manual";
    /// <summary>Lifecycle: Pending, Open, Partial, Closed, Stopped.</summary>
    public string LifecycleState { get; set; } = "Open";
    /// <summary>Stage 1 (market) filled.</summary>
    public bool Stage1Filled { get; set; } = true;
    /// <summary>Stage 2 (limit) filled.</summary>
    public bool Stage2Filled { get; set; }
    /// <summary>Stage 3 (limit) filled.</summary>
    public bool Stage3Filled { get; set; }

    #endregion

    #region Risk intelligence (additive)

    /// <summary>Risk (USDT) allocated to this trade.</summary>
    public decimal RiskPerTradeUsdt { get; set; }
    /// <summary>Max loss (USDT) allowed for this position.</summary>
    public decimal MaxLossAllowedUsdt { get; set; }
    /// <summary>Current drawdown from peak (%).</summary>
    public decimal CurrentDrawdownPercent { get; set; }
    /// <summary>Realized PnL (e.g. from partial closes).</summary>
    public decimal RealizedPnL { get; set; }
    /// <summary>Estimated fees (optional).</summary>
    public decimal FeesEstimate { get; set; }

    #endregion

    #region SL/TP + trailing tracking (additive)

    /// <summary>Trailing activation threshold (%).</summary>
    public decimal TrailingActivationPercent { get; set; }
    /// <summary>Trailing step (%).</summary>
    public decimal TrailingStepPercent { get; set; }
    /// <summary>Last time trailing stop was updated.</summary>
    public DateTime? LastTrailingUpdateAt { get; set; }

    #endregion

    #region Trade Memory (snapshot at first order – never forget first SL/TP)

    /// <summary>İlk emir anında alınan snapshot zamanı; null ise henüz kayıt yok.</summary>
    public DateTime? SnapshotTakenAt { get; set; }
    /// <summary>İlk hedef fiyat (TP1); kâr hafızası – aşağı çekilmez.</summary>
    public decimal InitialTakeProfitPrice { get; set; }
    /// <summary>İkinci hedef (TP2).</summary>
    public decimal SnapshotTP2 { get; set; }
    /// <summary>Üçüncü hedef (TP3).</summary>
    public decimal SnapshotTP3 { get; set; }
    /// <summary>İlk analiz derecesi (AAA/AA/A).</summary>
    public string? SnapshotRating { get; set; }
    /// <summary>Stop sebebi (ATR, OB, swing low vb.).</summary>
    public string? StopLossReason { get; set; }
    /// <summary>İlk analizde BOS vardı mı?</summary>
    public bool SnapshotHasBOS { get; set; }
    /// <summary>İlk analizde CHoCH vardı mı?</summary>
    public bool SnapshotHasCHoCH { get; set; }
    /// <summary>İlk analizde FVG/OB vardı mı?</summary>
    public bool SnapshotHasFVG { get; set; }
    /// <summary>İlk trend yönü.</summary>
    public string? SnapshotTrendDirection { get; set; }
    /// <summary>Trailing aktivasyon noktası (örn. +%1.2).</summary>
    public decimal TrailingActivationPointPercent { get; set; }
    /// <summary>TP1'de kısmi satış oranı (0–1).</summary>
    public decimal PartialSellAtTP1Percent { get; set; }
    /// <summary>TP1 kısmi satış yapıldığı zaman (bir kez).</summary>
    public DateTime? TP1PartialSoldAt { get; set; }

    #endregion

    #region Laddered execution (additive)

    /// <summary>Planned entry price stage 1.</summary>
    public decimal PlannedEntryPrice1 { get; set; }
    /// <summary>Planned entry price stage 2.</summary>
    public decimal PlannedEntryPrice2 { get; set; }
    /// <summary>Planned entry price stage 3.</summary>
    public decimal PlannedEntryPrice3 { get; set; }
    /// <summary>Filled quantity at stage 1.</summary>
    public decimal FilledStage1Quantity { get; set; }
    /// <summary>Filled quantity at stage 2.</summary>
    public decimal FilledStage2Quantity { get; set; }
    /// <summary>Filled quantity at stage 3.</summary>
    public decimal FilledStage3Quantity { get; set; }
    /// <summary>Optional partial close history (e.g. JSON).</summary>
    public string? PartialCloseHistory { get; set; }

    #endregion

    #region Computed (read-only)

    /// <summary>Pozisyon süresi.</summary>
    public TimeSpan Duration => DateTime.UtcNow - OpenedAt;

    /// <summary>Pozisyon açık mı?</summary>
    public bool IsOpen => Status == PositionStatus.OPEN;

    /// <summary>Pozisyon kapalı mı?</summary>
    public bool IsClosed => Status == PositionStatus.CLOSED;

    /// <summary>Kâr/zarar yüzdesi (InvestedAmount bazlı).</summary>
    public decimal ProfitPercent => InvestedAmount > 0
        ? (CurrentValue - InvestedAmount) / InvestedAmount * 100
        : 0;

    /// <summary>Risk/ödül oranı (TP-Entry)/(Entry-SL); geçerli değilse 0.</summary>
    public decimal RiskRewardRatio
    {
        get
        {
            if (EntryPrice <= 0 || StopLoss >= EntryPrice) return 0;
            decimal risk = EntryPrice - StopLoss;
            if (risk <= 0) return 0;
            if (TakeProfit <= EntryPrice) return 0;
            decimal reward = TakeProfit - EntryPrice;
            return reward / risk;
        }
    }

    #endregion
}

/// <summary>Pozisyon durumu; mevcut kullanım korunur.</summary>
public enum PositionStatus
{
    OPEN,
    CLOSED
}
