namespace MaskAL.Domain.TradingBot;

/// <summary>
/// Global institutional-grade AI quant constants — single source of truth for algorithm defaults.
/// TradingBot algoritma sabitleri (TRADINGBOT_SCANNER_PORTFOLIO_ANALIZ_RAPORU B.1).
/// Phases 2, 4, 5, 6, 9, 10 depend on this file; all existing constants and access paths are preserved.
/// </summary>
/// <remarks>
/// Değişiklik yaparken rapor B.1 ve Bölüm F.7 (kar odaklı parametreler) ile uyumu koruyun.
/// Kritik sınırlar: K1 1.0–4.0, R2 0–1, skor 0–100, oranlar pozitif.
/// Additive only: new constants and groups may be added; existing names and values must not break.
/// </remarks>
public static class TradingBotConstants
{
    #region 1) Engine Versioning

    /// <summary>Engine version identifier for audit and diagnostics.</summary>
    public const string EngineVersion = "2.0.0";

    /// <summary>Default engine profile name.</summary>
    public const string DefaultEngineProfile = "Institutional";

    #endregion

    #region 2) Execution Engine Defaults

    /// <summary>Default execution timeout (seconds).</summary>
    public const int DefaultExecutionTimeoutSec = 30;

    /// <summary>Minimum execution delay between orders (seconds).</summary>
    public const int MinExecutionDelaySec = 1;

    /// <summary>Maximum execution attempts per order.</summary>
    public const int MaxExecutionAttempts = 3;

    #endregion

    #region Valid Ranges (doğrulama ve clamp için)

    /// <summary>Skor geçerli aralığı (min).</summary>
    public const decimal ScoreMin = 0m;

    /// <summary>Skor geçerli aralığı (max).</summary>
    public const decimal ScoreMax = 100m;

    /// <summary>R² geçerli aralığı (min).</summary>
    public const decimal R2Min = 0m;

    /// <summary>R² geçerli aralığı (max).</summary>
    public const decimal R2Max = 1m;

    /// <summary>K1 (SL ATR çarpanı) alt sınırı — daha aşağısı aşırı dar stop.</summary>
    public const decimal K1AbsoluteMin = 1.0m;

    /// <summary>K1 üst sınırı — daha yukarısı aşırı geniş stop.</summary>
    public const decimal K1AbsoluteMax = 4.0m;

    /// <summary>K2 (TP ATR çarpanı) alt sınırı.</summary>
    public const decimal K2AbsoluteMin = 1.0m;

    /// <summary>K2 üst sınırı.</summary>
    public const decimal K2AbsoluteMax = 6.0m;

    /// <summary>Arka plan aralığı minimum (saniye).</summary>
    public const int BackgroundIntervalSecMin = 5;

    /// <summary>Arka plan aralığı maksimum (saniye).</summary>
    public const int BackgroundIntervalSecMax = 300;

    #endregion

    #region 3) AI Scoring & Institutional Rating (AAA / AA / A / B / C)

    /// <summary>AAA için minimum skor.</summary>
    public static readonly decimal MinScoreAaa = 85m;

    /// <summary>AAA için minimum R² (Faz 9 / F.7: 0.78).</summary>
    public static readonly decimal MinR2Aaa = 0.78m;

    /// <summary>AA için minimum skor.</summary>
    public static readonly decimal MinScoreAa = 75m;

    /// <summary>AA için minimum R² (Faz 9 / F.7: 0.65).</summary>
    public static readonly decimal MinR2Aa = 0.65m;

    /// <summary>A için minimum skor (otomatik alımda kullanılmaz; listeleme için).</summary>
    public static readonly decimal MinScoreA = 70m;

    /// <summary>A için minimum R².</summary>
    public static readonly decimal MinR2A = 0.50m;

    /// <summary>B için minimum skor; altı C.</summary>
    public static readonly decimal MinScoreB = 50m;

    /// <summary>Institutional confirmed (AAA) minimum score threshold.</summary>
    public static readonly decimal InstitutionalMinScore = MinScoreAaa;

    /// <summary>Institutional confirmed (AAA) minimum R² threshold.</summary>
    public static readonly decimal InstitutionalMinR2 = MinR2Aaa;

    /// <summary>PassesFilters için minimum R² (otomatik alım ile aynı kriter — rapor B.2 adım 7).</summary>
    public static readonly decimal PassesFiltersMinR2 = MinR2Aa;

    /// <summary>Otomatik alım yapılacak reytingler (A dahil edilmemeli — rapor C.1).</summary>
    public static readonly IReadOnlyList<string> AutoBuyRatings = new[] { "AA", "AAA" };

    /// <summary>Verilen reyting otomatik alım için geçerli mi?</summary>
    public static bool IsAutoBuyRating(string? rating)
    {
        if (string.IsNullOrWhiteSpace(rating)) return false;
        return AutoBuyRatings.Contains(rating.Trim().ToUpperInvariant());
    }

    #endregion

    #region 4) Order Blocks & SMC Structure

    /// <summary>Order block confirmation required for institutional entry.</summary>
    public const bool RequireOrderBlockConfirmation = true;

    /// <summary>Minimum order block strength (0–1) to consider valid.</summary>
    public static readonly decimal OrderBlockMinStrength = 0.6m;

    /// <summary>Break of structure (BOS) required for AAA confirmation.</summary>
    public const bool RequireBOSForAaa = true;

    /// <summary>Change of character (CHoCH) required for trend confirmation.</summary>
    public const bool RequireChoCHForEntry = false;

    #endregion

    #region 5) FVG (Fair Value Gap) Detection

    /// <summary>FVG minimum size (ATR multiplier) to consider valid.</summary>
    public static readonly decimal FVGMinAtrMultiplier = 0.2m;

    /// <summary>FVG minimum imbalance ratio (gap size vs body).</summary>
    public static readonly decimal FVGMinImbalanceRatio = 1.2m;

    /// <summary>FVG maximum age in candles before invalidation.</summary>
    public const int FVGMaxAgeCandles = 20;

    #endregion

    #region 6) Stop Loss / Take Profit (ATR çarpanları)

    /// <summary>Stop loss ATR çarpanı alt sınırı (dar stop önleme; rapor C.4).</summary>
    public static readonly decimal K1Min = 1.8m;

    /// <summary>Düşük volatilite SL çarpanı (1.5 yerine 1.8 — rapor).</summary>
    public static readonly decimal K1LowVol = 1.8m;

    /// <summary>Normal volatilite SL çarpanı.</summary>
    public static readonly decimal K1Normal = 2.0m;

    /// <summary>Yüksek volatilite SL çarpanı.</summary>
    public static readonly decimal K1HighVol = 2.5m;

    /// <summary>TP/SL oranı alt sınırı (Faz 9 / F.7: 2.0 — k2/k1 ≥ bu değer).</summary>
    public static readonly decimal MinRewardRiskRatio = 2.0m;

    /// <summary>Düşük volatilite TP çarpanı (k2).</summary>
    public static readonly decimal K2LowVol = 2.0m;

    /// <summary>Normal volatilite TP çarpanı (k2).</summary>
    public static readonly decimal K2Normal = 3.0m;

    /// <summary>Yüksek volatilite TP çarpanı (k2).</summary>
    public static readonly decimal K2HighVol = 4.0m;

    /// <summary>Default stop loss ATR multiplier (when no volatility regime).</summary>
    public static readonly decimal DefaultStopLossAtrMult = K1Normal;

    /// <summary>Default take profit ATR multiplier (when no volatility regime).</summary>
    public static readonly decimal DefaultTakeProfitAtrMult = K2Normal;

    /// <summary>TP stage targets (reward multiples): e.g. 1.0, 1.5, 2.0 for partial TP.</summary>
    public static readonly IReadOnlyList<decimal> TPStageTargets = new[] { 1.0m, 1.5m, 2.0m };

    /// <summary>Volatilite rejimine göre k1 döndürür; K1Min altına düşmez (rapor B.2 adım 4).</summary>
    public static decimal GetK1FromBbWidth(decimal bbWidth)
    {
        decimal k1 = bbWidth < BbWidthLowVolThreshold ? K1LowVol
            : bbWidth > BbWidthHighVolThreshold ? K1HighVol
            : K1Normal;
        return ClampK1(k1);
    }

    /// <summary>Volatilite rejimine göre k2 döndürür; k2 ≥ k1 * MinRewardRiskRatio garanti eder.</summary>
    public static decimal GetK2FromBbWidth(decimal bbWidth)
    {
        decimal k2 = bbWidth < BbWidthLowVolThreshold ? K2LowVol
            : bbWidth > BbWidthHighVolThreshold ? K2HighVol
            : K2Normal;
        return k2;
    }

    /// <summary>K1'i K1Min ile K1AbsoluteMax arasına sıkıştırır.</summary>
    public static decimal ClampK1(decimal k1)
    {
        if (k1 < K1Min) return K1Min;
        if (k1 > K1AbsoluteMax) return K1AbsoluteMax;
        return k1;
    }

    /// <summary>K2'yi en az k1 * MinRewardRiskRatio ve K2AbsoluteMax ile sınırlar.</summary>
    public static decimal ClampK2(decimal k1, decimal k2)
    {
        decimal minK2 = k1 * MinRewardRiskRatio;
        if (k2 < minK2) k2 = minK2;
        if (k2 > K2AbsoluteMax) k2 = K2AbsoluteMax;
        return k2;
    }

    #endregion

    #region 7) OTE Laddered Order Engine

    /// <summary>Default number of ladder stages (e.g. 3 = market + 2 limit).</summary>
    public const int DefaultLadderStages = 3;

    /// <summary>Ladder stage 2 ATR multiplier (distance below entry).</summary>
    public static readonly decimal LadderStage2AtrMult = 0.5m;

    /// <summary>Ladder stage 3 ATR multiplier (distance below entry).</summary>
    public static readonly decimal LadderStage3AtrMult = 1.0m;

    /// <summary>Ladder stage 2 fallback: giriş fiyatının çarpanı (ATR hesaplanamazsa veya fiyat ≤ 0).</summary>
    public static readonly decimal LadderStage2FallbackPercent = 0.995m;

    /// <summary>Ladder stage 3 fallback: giriş fiyatının çarpanı (ATR hesaplanamazsa veya fiyat ≤ 0).</summary>
    public static readonly decimal LadderStage3FallbackPercent = 0.985m;

    /// <summary>Seconds to wait before requoting a ladder limit order.</summary>
    public const int LadderRequoteSeconds = 60;

    /// <summary>Seconds after which unfilled ladder orders may be cancelled.</summary>
    public const int LadderCancelUnfilledAfterSeconds = 86400;

    /// <summary>Kademe dolumunda SL/TP hesaplamak için varsayılan k1 (rapor B.3 — "k1=2.0, k2=3.0").</summary>
    public static readonly decimal LadderFillDefaultK1 = 2.0m;

    /// <summary>Kademe dolumunda SL/TP hesaplamak için varsayılan k2.</summary>
    public static readonly decimal LadderFillDefaultK2 = 3.0m;

    /// <summary>FAZ 6 (6.2 Seçenek C): ATR yoksa kademe dolumunda kullanılan fallback — entry fiyatının bu oranı (örn. %2).</summary>
    public static readonly decimal LadderFillAtrFallbackPercent = 0.02m;

    /// <summary>Kademe 2 limit fiyatı: entryPrice - LadderStage2AtrMult*atr; geçersizse entryPrice * LadderStage2FallbackPercent.</summary>
    public static decimal GetLadderStage2Price(decimal entryPrice, decimal atr)
    {
        if (entryPrice <= 0 || atr < 0) return entryPrice * LadderStage2FallbackPercent;
        decimal price = entryPrice - (LadderStage2AtrMult * atr);
        return price > 0 ? price : entryPrice * LadderStage2FallbackPercent;
    }

    /// <summary>Kademe 3 limit fiyatı: entryPrice - LadderStage3AtrMult*atr; geçersizse entryPrice * LadderStage3FallbackPercent.</summary>
    public static decimal GetLadderStage3Price(decimal entryPrice, decimal atr)
    {
        if (entryPrice <= 0 || atr < 0) return entryPrice * LadderStage3FallbackPercent;
        decimal price = entryPrice - (LadderStage3AtrMult * atr);
        return price > 0 ? price : entryPrice * LadderStage3FallbackPercent;
    }

    #endregion

    #region 8) Risk Management Core

    /// <summary>İşlem başına risk (USDT); config'e taşınabilir.</summary>
    public static readonly decimal RiskPerTradeUsdt = 100m;

    /// <summary>Default risk per trade (USDT) when no override.</summary>
    public static readonly decimal DefaultRiskPerTradeUsdt = RiskPerTradeUsdt;

    /// <summary>Maximum risk per trade as percentage of balance (guardrail).</summary>
    public static readonly decimal MaxRiskPerTradePct = 5m;

    /// <summary>Maximum portfolio risk (sum of position risks) as percentage of balance.</summary>
    public static readonly decimal MaxPortfolioRiskPct = 25m;

    /// <summary>Günlük maksimum kayıp (USDT); bu tutar aşılırsa o gün yeni otomatik alım yapılmaz (F.3).</summary>
    public static readonly decimal DailyLossLimitUsdt = 500m;

    /// <summary>Günlük zarar limiti alternatifi: bakiyenin bu yüzdesi aşılırsa da alım durdurulur (örn. %5).</summary>
    public static readonly decimal DailyLossLimitPercentOfBalance = 5m;

    /// <summary>Maximum daily loss (USDT) — hard cap; alias for DailyLossLimitUsdt.</summary>
    public static readonly decimal MaxDailyLossUsdt = DailyLossLimitUsdt;

    /// <summary>Maximum drawdown (percent from peak equity) before risk reduction.</summary>
    public static readonly decimal MaxDrawdownPct = 15m;

    /// <summary>nATR bu eşiği aştığında risk tutarı düşürülür (volatil coinlerde daha az risk — F.3).</summary>
    public static readonly decimal nATRThresholdForReducedRisk = 5m;

    /// <summary>Yüksek nATR (volatil) coinlerde işlem başına risk (USDT); nATR &gt; eşik iken kullanılır.</summary>
    public static readonly decimal RiskPerTradeHighVolatilityUsdt = 50m;

    /// <summary>FAZ 10 (F.3): nATR'ye göre işlem başına risk tutarı — yüksek volatilitede 50, normalde 100 USDT. nATR ≤ 0 veya anlamsızsa normal risk kullanılır.</summary>
    public static decimal GetRiskPerTradeUsdtByNATR(decimal nATR)
    {
        if (nATR <= 0 || nATR > 100m) return RiskPerTradeUsdt; // Anormal nATR koruması
        return nATR > nATRThresholdForReducedRisk ? RiskPerTradeHighVolatilityUsdt : RiskPerTradeUsdt;
    }

    /// <summary>Günlük toplam zarar (realized + unrealized) limiti aşıldı mı? (F.3). Limit aşımı: toplam zarar &gt; sabit USDT limiti VEYA (bakiye&gt;0 ve toplam zarar &gt; bakiyenin %X'i).</summary>
    /// <param name="totalDailyLossUsdt">Bugünkü gerçekleşen zarar + açık pozisyonlardaki gerçekleşmemiş zarar (pozitif büyüklük).</param>
    /// <param name="referenceBalanceUsdt">Bakiye (0 ise yüzde kontrolü yapılmaz).</param>
    public static bool IsDailyLossLimitExceeded(decimal totalDailyLossUsdt, decimal referenceBalanceUsdt = 0)
    {
        return IsDailyLossLimitExceeded(totalDailyLossUsdt, referenceBalanceUsdt, null, null);
    }

    /// <summary>Günlük zarar limiti kontrolü — config override destekli (FAZ 10 F.3). limitUsdt veya percentOfBalance null ise sabit değer kullanılır.</summary>
    public static bool IsDailyLossLimitExceeded(decimal totalDailyLossUsdt, decimal referenceBalanceUsdt, decimal? limitUsdt, decimal? percentOfBalance)
    {
        if (totalDailyLossUsdt <= 0) return false;
        decimal limit = limitUsdt ?? DailyLossLimitUsdt;
        decimal pct = percentOfBalance ?? DailyLossLimitPercentOfBalance;
        if (limit > 0 && totalDailyLossUsdt > limit) return true;
        if (referenceBalanceUsdt > 0 && pct > 0 && totalDailyLossUsdt > referenceBalanceUsdt * (pct / 100m))
            return true;
        return false;
    }

    #endregion

    #region 9) Trailing Stop-Loss

    /// <summary>Trailing stop'un devreye girmesi için minimum kâr % (girişe göre).</summary>
    public static readonly decimal TrailingActivationPercent = 1.5m;

    /// <summary>Zirveden % aşağı trailing mesafesi.</summary>
    public static readonly decimal TrailingPercentBelowPeak = 1.5m;

    /// <summary>Trailing stop formülü: newStop = price * (1 - TrailingPercentBelowPeak/100).</summary>
    public static readonly decimal TrailingMultiplier = 1m - (TrailingPercentBelowPeak / 100m);

    /// <summary>Trailing step (minimum move in percent before updating stop).</summary>
    public static readonly decimal TrailingStepPercent = 0.25m;

    /// <summary>Trailing maximum distance below peak (percent) — hard cap.</summary>
    public static readonly decimal TrailingMaxDistanceBelowPeakPct = 5m;

    /// <summary>
    /// FAZ 5 (rapor B.4): Trailing stop için geçerli stop fiyatı. Orijinal SL ezilmez: Max(price * TrailingMultiplier, initialStopLoss).
    /// </summary>
    /// <param name="currentPrice">Anlık fiyat (zirve veya güncel).</param>
    /// <param name="initialStopLoss">Pozisyonun orijinal stop'u; trailing bu değerin altına inmez.</param>
    /// <returns>Borsa hassasiyetinde yuvarlanmış effective stop.</returns>
    public static decimal GetEffectiveTrailingStop(decimal currentPrice, decimal initialStopLoss)
    {
        if (currentPrice <= 0) return initialStopLoss;
        decimal newStop = currentPrice * TrailingMultiplier;
        decimal effective = newStop > initialStopLoss ? newStop : initialStopLoss;
        return Math.Round(effective, PriceDecimalPlaces);
    }

    #endregion

    #region 10) Position Sizing & Capital Allocation

    /// <summary>Sembol başına maksimum pozisyon büyüklüğü (USDT).</summary>
    public static readonly decimal MaxPositionSizeUsdt = 2000m;

    /// <summary>Maximum number of open positions (same as MaxOpenPositions; use that for single source).</summary>
    public static readonly int MaxPositionCount = 20;

    /// <summary>Maximum allocation to a single coin (percent of portfolio).</summary>
    public static readonly decimal MaxCoinAllocationPct = 20m;

    /// <summary>Minimum order size (USDT) — exchange and risk guardrail.</summary>
    public static readonly decimal MinOrderUsdt = 10m;

    /// <summary>Maximum single order size (USDT) — guardrail.</summary>
    public static readonly decimal MaxOrderUsdt = 5000m;

    /// <summary>Position split rule: stage1 ratio (e.g. 0.4 = 40% at market).</summary>
    public static readonly decimal PositionSplitStage1Ratio = 0.4m;

    /// <summary>Position split rule: stage2 ratio.</summary>
    public static readonly decimal PositionSplitStage2Ratio = 0.3m;

    /// <summary>Position split rule: stage3 ratio.</summary>
    public static readonly decimal PositionSplitStage3Ratio = 0.3m;

    #endregion

    #region 11) Liquidity & Spread Filters

    /// <summary>Minimum 24h volume (USDT) for a symbol to be tradable.</summary>
    public static readonly decimal MinVolume24hUsdt = 1_000_000m;

    /// <summary>Maximum allowed spread (percent) for entry — guardrail.</summary>
    public static readonly decimal MaxSpreadPct = 0.5m;

    /// <summary>Minimum order book depth (USDT) for safe execution.</summary>
    public static readonly decimal MinOrderBookDepthUsdt = 50_000m;

    #endregion

    #region 12) Cooldowns & Anti-Spam

    /// <summary>Cooling-off: Bu sembolde son X dakikada kapanan işlem varsa otomatik alım yapılmaz.</summary>
    public static readonly int CoolingOffMinutes = 60;

    /// <summary>Cooldown between two trade executions (seconds).</summary>
    public const int CooldownBetweenTradesSec = 5;

    /// <summary>Cooldown after a losing trade (seconds) before same symbol.</summary>
    public const int CooldownAfterLossSec = 300;

    /// <summary>Maximum signals per hour to process (anti-spam).</summary>
    public const int MaxSignalsPerHour = 60;

    #endregion

    #region 13) Emergency / Fail-Safe

    /// <summary>Emergency stop: disable all new entries when enabled.</summary>
    public const bool EmergencyStopDefault = false;

    /// <summary>Emergency stop: maximum open positions before auto-pause.</summary>
    public static readonly int EmergencyMaxOpenPositionsCap = 25;

    /// <summary>Emergency: pause trading if daily loss exceeds this multiple of DailyLossLimitUsdt.</summary>
    public static readonly decimal EmergencyDailyLossMultiplier = 1.0m;

    /// <summary>Emergency: close all positions if drawdown exceeds this percent.</summary>
    public static readonly decimal EmergencyDrawdownPct = 25m;

    /// <summary>EMERGENCY_DUMP: Pozisyon açıldıktan en az bu kadar dakika geçmeden dump tetiklenmez (SL/TP'ye zaman tanır).</summary>
    public static readonly int EmergencyDumpMinHoldMinutes = 30;

    /// <summary>EMERGENCY_DUMP: Skor bu değerin altına düşerse + zararda ise dump (önceden 45; 35 = daha az erken kesim).</summary>
    public static readonly decimal EmergencyDumpScoreThreshold = 35m;

    /// <summary>EMERGENCY_DUMP: Order book pressure bu değerin altında + zararda ise dump (önceden -0.3; -0.5 = daha sert satış baskısı).</summary>
    public static readonly decimal EmergencyDumpOrderBookPressureThreshold = -0.5m;

    /// <summary>EMERGENCY_DUMP: RSI bu değerin altında + zararda iken dump (0 = RSI kuralı kapalı; 28 kullanılıyordu ve oversold'da erken satışa neden oluyordu).</summary>
    public static readonly decimal EmergencyDumpRsiThreshold = 0m;

    #endregion

    #region 14) Logging / Diagnostics / Audit

    /// <summary>Enable reward/risk ratio logging.</summary>
    public const bool EnableRatioLogging = true;

    /// <summary>Enable audit trail for order decisions.</summary>
    public const bool EnableAuditTrail = true;

    /// <summary>Log level for execution details (0=off, 1=minimal, 2=verbose).</summary>
    public const int LogExecutionDetailLevel = 1;

    /// <summary>Diagnostic mode: log all scoring inputs.</summary>
    public const bool DiagnosticScoringInputs = false;

    #endregion

    #region Kademe miktar oranları (rapor: K1 %40, K2–K3 %30+%30)

    /// <summary>Kademe 1 (market) miktar oranı.</summary>
    public static readonly decimal LadderStage1QuantityRatio = 0.4m;

    /// <summary>Kademe 2 (limit) miktar oranı.</summary>
    public static readonly decimal LadderStage2QuantityRatio = 0.3m;

    /// <summary>Kademe 3 (limit) miktar oranı.</summary>
    public static readonly decimal LadderStage3QuantityRatio = 0.3m;

    #endregion

    #region Maksimum pozisyon & arka plan (FAZ 9)

    /// <summary>Maksimum eşzamanlı açık pozisyon; aşılırsa yeni otomatik alım yapılmaz.</summary>
    public static readonly int MaxOpenPositions = 20;

    /// <summary>Arka plan risk/kademe kontrolü aralığı (saniye).</summary>
    public const int BackgroundRiskIntervalSec = 20;

    /// <summary>Arka plan aralığını geçerli sınırlara sıkıştırır.</summary>
    public static int ClampBackgroundIntervalSec(int seconds)
    {
        if (seconds < BackgroundIntervalSecMin) return BackgroundIntervalSecMin;
        if (seconds > BackgroundIntervalSecMax) return BackgroundIntervalSecMax;
        return seconds;
    }

    #endregion

    #region Giriş kalitesi & hacim (FAZ 9 — F.1, F.4)

    /// <summary>Giriş kalitesi: 1h ve 4h skorları en az bu değer (F.1).</summary>
    public static readonly decimal ScoreMultiTimeframeMin = 65m;

    /// <summary>Hacim onayı: recentVol/avgVol >= bu oran (son 5 mum / 20 mum).</summary>
    public static readonly decimal VolumeConfirmRatio = 1.2m;

    /// <summary>Z-Score üst sınırı; aşırı tepede alım yapılmaz (ZScore &lt; bu değer).</summary>
    public static readonly decimal ZScoreMaxForEntry = 2.0m;

    /// <summary>AA için minimum ADX(1h, 14); trend yoksa AA verilmez (F.4).</summary>
    public static readonly decimal ADXMinForAa = 20m;

    /// <summary>ADX &lt; bu değer ise sadece AAA kabul; AA verilmez (F.4).</summary>
    public static readonly decimal ADXMinForAaFloor = 15m;

    /// <summary>FAZ 9 (F.1): Hacim onayı — recentVol/avgVol >= VolumeConfirmRatio; avgVol &gt; 0 gerekli.</summary>
    public static bool PassesVolumeConfirm(decimal recentVol, decimal avgVol)
    {
        if (avgVol <= 0) return false;
        return (recentVol / avgVol) >= VolumeConfirmRatio;
    }

    /// <summary>FAZ 9 (F.1): Çok zaman dilimi — Score1h ve Score4h >= eşik, slope pozitif.</summary>
    public static bool PassesMultiTimeframeScore(decimal score1h, decimal score4h, decimal regressionSlope1h)
    {
        return score1h >= ScoreMultiTimeframeMin && score4h >= ScoreMultiTimeframeMin && regressionSlope1h > 0;
    }

    /// <summary>FAZ 9 (F.1): Z-Score giriş filtresi — aşırı tepede alım yapılmaz.</summary>
    public static bool PassesZScoreForEntry(decimal zScore)
    {
        return zScore < ZScoreMaxForEntry;
    }

    #endregion

    #region Bollinger / volatilite rejim eşikleri (CoinAnalyzer uyumlu)

    /// <summary>Bollinger width bu değerin altındaysa düşük volatilite kabul edilir.</summary>
    public static readonly decimal BbWidthLowVolThreshold = 0.02m;

    /// <summary>Bollinger width bu değerin üstündeyse yüksek volatilite kabul edilir.</summary>
    public static readonly decimal BbWidthHighVolThreshold = 0.10m;

    #endregion

    #region FAZ 4 — Whale/Sentiment placeholder (rapor C.5, §2.5)

    /// <summary>On-chain balina verisi yokken kullanılan nötr değer; skorlama ve alım kararında kullanılmaz.</summary>
    public const int WhaleTransfersPlaceholder = 0;

    /// <summary>Sentiment verisi yokken kullanılan nötr değer; skorlama ve alım kararında kullanılmaz.</summary>
    public const decimal SentimentScorePlaceholder = 0m;

    #endregion

    #region Precision (borsa uyumu)

    /// <summary>RecommendedQuantity ve fiyat round için ondalık basamak (borsa LOT_SIZE uyumu).</summary>
    public const int QuantityDecimalPlaces = 8;

    /// <summary>Stop Loss / Take Profit fiyat round için ondalık basamak.</summary>
    public const int PriceDecimalPlaces = 8;

    #endregion
}
