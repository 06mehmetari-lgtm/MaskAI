namespace MaskAL.Domain.TradingBot.Models;

/// <summary>
/// Institutional-grade AI analysis result: scoring, SMC/FVG, risk, trade readiness, explainability (Phases 9, 10).
/// </summary>
/// <remarks>Backward compatible with CoinAnalyzer, CryptoAIService, TradingBotController, Portfolio, TradeHistoryService.</remarks>
public class CoinAnalysis
{
    #region Identity & price

    public string Symbol { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public decimal Change24h { get; set; }
    public decimal Volume24h { get; set; }

    #endregion

    #region Trend indicators

    public decimal EMA20 { get; set; }
    public decimal EMA50 { get; set; }
    public decimal EMA200 { get; set; }
    public decimal MACD { get; set; }
    public decimal MACDSignal { get; set; }
    public decimal MACDHistogram { get; set; }
    public decimal ADX { get; set; }

    #endregion

    #region Momentum indicators

    public decimal RSI { get; set; }
    public decimal StochK { get; set; }
    public decimal StochD { get; set; }

    #endregion

    #region Volatility indicators

    public decimal ATR { get; set; }
    /// <summary>Normalized ATR (%).</summary>
    public decimal nATR { get; set; }
    public decimal Volatility24h { get; set; }
    public decimal Volatility7d { get; set; }
    public decimal BollingerUpper { get; set; }
    public decimal BollingerMiddle { get; set; }
    public decimal BollingerLower { get; set; }

    #endregion

    #region Statistical modeling

    public decimal ZScore { get; set; }
    public decimal RegressionSlope { get; set; }
    /// <summary>R-Squared (güvenilirlik katsayısı).</summary>
    public decimal R2 { get; set; }
    /// <summary>|Slope| * R2.</summary>
    public decimal ConfidenceScore { get; set; }
    public decimal ProbabilityRise { get; set; }
    public decimal ProbabilityFall { get; set; }
    /// <summary>EV = (Pwin * AvgWin) - (Plose * AvgLoss).</summary>
    public decimal ExpectedValue { get; set; }
    public decimal KellyFraction { get; set; }
    public decimal OptimalF { get; set; }
    public decimal DurbinWatson { get; set; }
    public decimal DivergenceScore { get; set; }

    #endregion

    #region Ichimoku cloud

    public decimal IchimokuTenkan { get; set; }
    public decimal IchimokuKijun { get; set; }
    public decimal IchimokuSenkouA { get; set; }
    public decimal IchimokuSenkouB { get; set; }
    public bool IsAboveCloud { get; set; }
    /// <summary>FAZ 9 (F.4): 4h Ichimoku bulutunun üstünde mi; AA için zorunlu.</summary>
    public bool IsAboveCloud4h { get; set; }

    #endregion

    #region Candlestick & pivots

    public List<string> DetectedPatterns { get; set; } = new();
    public decimal PivotPoint { get; set; }
    public decimal Support1 { get; set; }
    public decimal Resistance1 { get; set; }

    #endregion

    #region Volume & financial

    public decimal OBV { get; set; }
    public decimal VWAP { get; set; }
    public string Rationale { get; set; } = string.Empty;
    public decimal BTC_Correlation { get; set; }

    #endregion

    #region Multi-layer scoring

    public decimal Score1m { get; set; }
    public decimal Score5m { get; set; }
    public decimal Score1h { get; set; }
    /// <summary>Institutional timeframe.</summary>
    public decimal Score4h { get; set; }
    public decimal BuyDepth { get; set; }
    public decimal SellDepth { get; set; }
    public decimal OrderbookImbalance { get; set; }
    public decimal RecommendedQuantity { get; set; }
    /// <summary>FAZ 10 (F.3): İşlem başına risk (USDT) — nATR'ye göre.</summary>
    public decimal EffectiveRiskPerTradeUsdt { get; set; }
    public string ExecutionType { get; set; } = "LIMIT";

    #endregion

    #region Score & rating

    public decimal Score { get; set; }
    public string TrendDirection { get; set; } = "NEUTRAL";
    public string InstitutionalRating { get; set; } = "B";
    public bool IsPumpDetected { get; set; }
    public bool IsDumpDetected { get; set; }
    public bool PassesFilters { get; set; }

    #endregion

    #region Risk & trailing

    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }
    public bool IsFallbackSignal { get; set; }
    public bool IsLowVolatilitySignal { get; set; }
    public decimal BreakEvenStop { get; set; }
    public decimal TrailingStop { get; set; }
    public List<decimal> ProfitLadder { get; set; } = new();

    #endregion

    #region Shadow trading

    public decimal ShadowEntryPrice { get; set; }
    public decimal ShadowPnL { get; set; }
    public bool IsShadowTradeActive { get; set; }

    #endregion

    #region Audit & placeholders

    public int WhaleTransfers { get; set; }
    public decimal SentimentScore { get; set; }
    public string AuditLog { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;

    #endregion

    #region Order book / depth analytics (Plan 3.2)

    /// <summary>Spread in basis points: (bestAsk - bestBid) / mid × 10^4.</summary>
    public decimal SpreadBps { get; set; }
    /// <summary>Order book pressure (bidVol - askVol) / (bidVol + askVol) ∈ [-1, 1].</summary>
    public decimal OrderBookPressure { get; set; }
    /// <summary>Depth in USDT within 0.5% of mid (bid+ask side).</summary>
    public decimal DepthUsdt05Pct { get; set; }

    #endregion

    #region Quantum score expansion (additive)

    /// <summary>Risk score 0–100 (higher = riskier).</summary>
    public decimal RiskScore { get; set; }
    /// <summary>Volatility score 0–100.</summary>
    public decimal VolatilityScore { get; set; }
    /// <summary>Liquidity score 0–100.</summary>
    public decimal LiquidityScore { get; set; }
    /// <summary>Spread penalty applied (e.g. 0–1).</summary>
    public decimal SpreadPenalty { get; set; }
    /// <summary>Trend strength 0–100.</summary>
    public decimal TrendStrengthScore { get; set; }
    /// <summary>Regime: Trend, Range, HighVolatility, LowLiquidity.</summary>
    public string RegimeType { get; set; } = string.Empty;

    #endregion

    #region Institutional structure flags (additive)

    public bool HasBOS { get; set; }
    public bool HasCHoCH { get; set; }
    public bool HasOrderBlock { get; set; }
    public bool HasFVG { get; set; }
    /// <summary>FVG strength 0–1.</summary>
    public decimal FVGStrength { get; set; }
    /// <summary>Order block strength 0–1.</summary>
    public decimal OBStrength { get; set; }

    #endregion

    #region Trade readiness (additive)

    /// <summary>Whether analysis suggests tradeable setup.</summary>
    public bool IsTradeable { get; set; }
    /// <summary>Reason to reject execution (if any).</summary>
    public string? RejectReason { get; set; }
    /// <summary>Suggested entry: Market or OTE Ladder.</summary>
    public string SuggestedEntryType { get; set; } = "Market";
    /// <summary>Planned ladder stage prices (e.g. stage 2, 3).</summary>
    public List<decimal>? LadderStagePrices { get; set; }
    public decimal SuggestedStopLossPercent { get; set; }
    public decimal SuggestedTakeProfitPercent { get; set; }
    public decimal SuggestedTrailingActivationPercent { get; set; }
    public decimal SuggestedTrailingStepPercent { get; set; }

    #endregion

    #region Explainability (additive)

    /// <summary>Short rationale summary.</summary>
    public string? RationaleSummary { get; set; }
    /// <summary>Institutional (SMC/BOS/FVG) rationale.</summary>
    public string? InstitutionalRationale { get; set; }
    /// <summary>Risk-related rationale.</summary>
    public string? RiskRationale { get; set; }
    /// <summary>Technical (indicators) rationale.</summary>
    public string? TechnicalRationale { get; set; }

    #endregion

    #region Computed (read-only)

    /// <summary>Trend direction is up.</summary>
    public bool IsBullish => string.Equals(TrendDirection, "UP", StringComparison.OrdinalIgnoreCase);

    /// <summary>Trend direction is down.</summary>
    public bool IsBearish => string.Equals(TrendDirection, "DOWN", StringComparison.OrdinalIgnoreCase);

    /// <summary>Rating is AA or AAA (institutional confirmation).</summary>
    public bool HasInstitutionalConfirmation =>
        string.Equals(InstitutionalRating, "AA", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(InstitutionalRating, "AAA", StringComparison.OrdinalIgnoreCase);

    /// <summary>Rating tier (AAA, AA, A, B, C).</summary>
    public string RatingTier => InstitutionalRating ?? "B";

    /// <summary>Analysis timestamp (UTC).</summary>
    public DateTime AnalyzedAtUtc => AnalyzedAt.Kind == DateTimeKind.Utc ? AnalyzedAt : AnalyzedAt.ToUniversalTime();

    #endregion
}
