using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.SignalR;
using MaskAL.Domain.TradingBot;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Analysis;
using MaskAL.Domain.TradingBot.Services;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.CloudPlatform.Infrastructure.Messaging;
using MaskAl_UI.Options;
using MaskAl_UI.Services;

namespace MaskAl_UI.Controllers;

/// <summary>
/// Institutional-grade command API for Scanner, Portfolio, and bot execution (Phase 7).
/// Mission Control interface: validation, guardrails, and safe responses.
/// </summary>
public class TradingBotController : Controller
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly MarketScanner _marketScanner;
    private readonly WalletService _walletService;
    private readonly PositionService _positionService;
    private readonly OrderExecutor _orderExecutor;
    private readonly TradeHistoryService _tradeHistory;
    private readonly TradingLogService _tradingLog;
    private readonly MarketCache _marketCache;
    private readonly TestCoinService _testCoinService;
    private readonly IOptions<TradingBotOptions> _options;
    private readonly IServiceProvider _serviceProvider;
    private readonly IHubContext<TradingHub> _hubContext;
    private readonly ILogger<TradingBotController> _logger;
    private readonly FastAlSatAnalysisService _fastAlSatService;

    public TradingBotController(
        IBinanceRestClient binanceClient,
        MarketScanner marketScanner,
        WalletService walletService,
        PositionService positionService,
        OrderExecutor orderExecutor,
        TradeHistoryService tradeHistory,
        TradingLogService tradingLog,
        MarketCache marketCache,
        TestCoinService testCoinService,
        IOptions<TradingBotOptions> options,
        IServiceProvider serviceProvider,
        IHubContext<TradingHub> hubContext,
        ILogger<TradingBotController> logger,
        FastAlSatAnalysisService fastAlSatService)
    {
        _binanceClient = binanceClient;
        _fastAlSatService = fastAlSatService;
        _marketScanner = marketScanner;
        _walletService = walletService;
        _positionService = positionService;
        _orderExecutor = orderExecutor;
        _tradeHistory = tradeHistory;
        _tradingLog = tradingLog;
        _marketCache = marketCache;
        _testCoinService = testCoinService;
        _options = options;
        _serviceProvider = serviceProvider;
        _hubContext = hubContext;
        _logger = logger;
    }

    #region Pages (Views)

    /// <summary>Test sayfası - Gerçek Binance verilerini göster.</summary>
    public IActionResult Test() => View();

    /// <summary>Test Sayfamız - Sanal test coin (TESTUSDT) ve alım tetikleyici.</summary>
    public IActionResult TestCoin() => View();

    /// <summary>Scanner sayfası - En iyi coinleri bul.</summary>
    public IActionResult Scanner() => View();

    /// <summary>Hızlı AlSat Analizi sayfası - 30 dakika içinde düşüş/çıkış ihtimali ve tahmini yüzde; Scanner ile aynı tasarım.</summary>
    public IActionResult HizliAlSatAnalizi() => View();

    /// <summary>Kaldıraç Scanner sayfası - Scanner ile aynı algoritma; kaldıraç derinliği ve karşılaştırma; Al listesi ile Portfolio'ya emir.</summary>
    public IActionResult LeverageScanner() => View();

    /// <summary>Portfolio sayfası - Paper trading.</summary>
    public IActionResult Portfolio() => View();

    /// <summary>LivePrices view.</summary>
    public IActionResult LivePrices() => View();

    /// <summary>Alım/satım ve kademe log sayfası.</summary>
    public IActionResult Log() => View();

    /// <summary>Oturum süresini yenilemek için hafif istek (cookie sliding expiration).</summary>
    [HttpGet]
    [Route("TradingBot/KeepAlive")]
    public IActionResult KeepAlive() => Json(new { ok = true, t = DateTime.UtcNow.ToString("o") });

    #endregion

    #region Test coin API (tüm teknik değerler — Scanner modal ile aynı yapı)

    /// <summary>TESTUSDT için tüm teknik değerleri döndürür (AI Puanı, Derece, R², EV, Kelly, skorlar, ADX, nATR, Z-Score, SL/TP, kademe, gerekçe vb.).</summary>
    [HttpGet]
    [Route("TradingBot/TestCoinData")]
    public IActionResult GetTestCoinData()
    {
        var a = BuildTestCoinAnalysis();
        if (a == null)
            return Json(new { success = false, error = "Test coin analizi oluşturulamadı." });

        var data = new
        {
            success = true,
            symbol = a.Symbol,
            score = a.Score,
            institutionalRating = a.InstitutionalRating,
            r2 = a.R2,
            ev = a.ExpectedValue,
            kelly = a.KellyFraction,
            score1m = 68m,
            score5m = 70m,
            score1h = a.Score1h,
            score4h = a.Score4h,
            adx = a.ADX,
            nATR = a.ATR > 0 && a.CurrentPrice > 0 ? (a.ATR / a.CurrentPrice) * 100 : 2m,
            zScore = a.ZScore,
            passesFilters = a.PassesFilters,
            stopLoss = a.StopLoss,
            takeProfit = a.TakeProfit,
            currentPrice = a.CurrentPrice,
            execType = a.ExecutionType ?? "MARKET",
            isAboveCloud = a.IsAboveCloud,
            isAboveCloud4h = a.IsAboveCloud4h,
            regimeType = a.RegimeType.Length > 0 ? a.RegimeType : "Trend",
            hasBOS = a.HasBOS,
            hasCHoCH = a.HasCHoCH,
            hasFVG = a.HasFVG,
            hasOrderBlock = a.HasOrderBlock,
            isTradeable = a.IsTradeable,
            rejectReason = a.RejectReason ?? "",
            suggestedEntryType = a.SuggestedEntryType ?? "Market",
            riskScore = a.RiskScore,
            volatilityScore = a.VolatilityScore,
            liquidityScore = a.LiquidityScore,
            trendStrengthScore = a.TrendStrengthScore,
            ladderStagePrices = a.LadderStagePrices,
            rationaleSummary = a.RationaleSummary ?? a.Rationale,
            rationale = a.Rationale,
            analyzedAt = a.AnalyzedAt
        };
        return Json(data);
    }

    #endregion

    #region Portfolio endpoints

    /// <summary>API: Portfolio bilgilerini al. skipPriceUpdate=true ile hızlı yanıt (fiyat/risk güncellemesi atlanır).</summary>
    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true, Duration = 0)]
    public async Task<IActionResult> GetPortfolio(string userId = "demo_user", bool skipPriceUpdate = false)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            if (string.IsNullOrWhiteSpace(userId)) userId = "demo_user";

            var wallet = _walletService.GetWallet(userId);
            if (wallet == null)
                wallet = _walletService.CreateWallet(userId);

            if (!skipPriceUpdate)
            {
                await _positionService.UpdateAllPositionPricesAsync(userId).ConfigureAwait(false);
                await _orderExecutor.ProcessPendingLadderOrdersAsync().ConfigureAwait(false);
                await _positionService.UpdatePositionsRiskAsync(userId, (pos, trigger) =>
            {
                SafeLog(LogLevel.Information, "Position {Id} hit {Trigger}, closing...", pos.Id, trigger);
                try
                {
                    _orderExecutor.ExecuteMarketOrderAsync(userId, pos.Symbol, OrderSide.SELL, pos.Quantity, null, trigger).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Error, ex, "GetPortfolio: Failed to close position {Id} on {Trigger}", pos.Id, trigger);
                }
            }, (pos, qtyToSell, price) =>
            {
                SafeLog(LogLevel.Information, "GetPortfolio: Position {Id} {Symbol} TP1 partial sell {Qty} @ {Price}.", pos.Id, pos.Symbol, qtyToSell, price);
                try
                {
                    _orderExecutor.ExecutePartialSellAsync(userId, pos.Symbol, qtyToSell, price, "TP1_PARTIAL").GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Error, ex, "GetPortfolio: TP1 partial sell failed for {Id} {Symbol}", pos.Id, pos.Symbol);
                }
            }).ConfigureAwait(false);
            }

            var positions = _positionService.GetOpenPositions(userId);
            var recentTrades = _tradeHistory.GetRecentTrades(userId, 20);
            var stats = _tradeHistory.GetStats(userId);

            var positionValue = _positionService.GetTotalPositionValue(userId);
            _walletService.UpdateTotalValue(userId, positionValue);

            var opts = _options.Value;
            int openPositionCount = positions.Count;
            int maxOpenPositions = opts.MaxOpenPositions > 0 ? opts.MaxOpenPositions : 20;
            decimal todayRealizedLossMagnitude = _tradeHistory.GetTodayRealizedLossMagnitude(userId);
            decimal unrealizedLossOpenPositionsUsdt = positions
                .Where(p => p.CurrentValue < p.InvestedAmount)
                .Sum(p => p.InvestedAmount - p.CurrentValue);
            decimal totalLossSoFar = todayRealizedLossMagnitude + unrealizedLossOpenPositionsUsdt;
            decimal limitUsdt = opts.DailyLossLimitUsdt > 0 ? opts.DailyLossLimitUsdt : 500m;
            decimal limitPct = opts.DailyLossLimitPercentOfBalance > 0 ? opts.DailyLossLimitPercentOfBalance : 5m;
            decimal referenceBalance = wallet.TotalValue > 0 ? wallet.TotalValue : wallet.InitialBalance;
            bool isDailyLossLimitExceeded = TradingBotConstants.IsDailyLossLimitExceeded(totalLossSoFar, referenceBalance, limitUsdt, limitPct);
            decimal remainingByUsdt = limitUsdt - totalLossSoFar;
            decimal remainingByPct = (referenceBalance * (limitPct / 100m)) - totalLossSoFar;
            decimal remainingLossBudgetUsdt = Math.Max(0, Math.Min(remainingByUsdt, remainingByPct));
            decimal riskPerTradeUsdt = opts.RiskPerTradeUsdt > 0 ? opts.RiskPerTradeUsdt : 100m;
            int estimatedRemainingTrades = riskPerTradeUsdt > 0 ? (int)Math.Max(0, Math.Floor(remainingLossBudgetUsdt / riskPerTradeUsdt)) : 0;
            decimal peakVal = wallet.PeakTotalValue > 0 ? wallet.PeakTotalValue : Math.Max(wallet.TotalValue, wallet.InitialBalance);
            decimal currentDrawdownPercent = peakVal > 0 ? ((peakVal - wallet.TotalValue) / peakVal) * 100 : 0;
            decimal maxDrawdownAllowedPercent = opts.MaxDrawdownPct > 0 ? opts.MaxDrawdownPct : 15m;
            bool isDrawdownLimitExceeded = currentDrawdownPercent >= maxDrawdownAllowedPercent;

            return Json(new
            {
                success = true,
                message = "OK",
                timestamp = timestamp,
                wallet = new
                {
                    initialBalance = wallet.InitialBalance,
                    currentBalance = wallet.CurrentBalance,
                    lockedBalance = wallet.LockedBalance,
                    totalValue = wallet.TotalValue,
                    totalPnL = wallet.TotalPnL,
                    totalPnLPercent = wallet.TotalPnLPercent
                },
                positions = positions.Select(p => new
                {
                    id = p.Id,
                    symbol = p.Symbol,
                    quantity = p.Quantity,
                    entryPrice = p.EntryPrice,
                    currentPrice = p.CurrentPrice,
                    unrealizedPnL = p.UnrealizedPnL,
                    unrealizedPnLPercent = p.UnrealizedPnLPercent,
                    investedAmount = p.InvestedAmount,
                    currentValue = p.CurrentValue,
                    duration = p.Duration.ToString(@"hh\:mm\:ss"),
                    rationale = p.Rationale,
                    sl = p.StopLoss,
                    tp = p.TakeProfit,
                    initialStopLoss = p.InitialStopLoss,
                    r2 = p.R2,
                    triggerSource = p.TriggerSource ?? "MANUAL",
                    trailingStopEnabled = p.TrailingStopEnabled,
                    entryStrategy = p.EntryStrategy ?? "Manual",
                    lifecycleState = p.LifecycleState ?? "Open",
                    stage1Filled = p.Stage1Filled,
                    stage2Filled = p.Stage2Filled,
                    stage3Filled = p.Stage3Filled,
                    riskPerTradeUsdt = p.RiskPerTradeUsdt,
                    maxLossAllowedUsdt = p.MaxLossAllowedUsdt,
                    plannedEntryPrice2 = p.PlannedEntryPrice2,
                    plannedEntryPrice3 = p.PlannedEntryPrice3,
                    trailingActivationPercent = p.TrailingActivationPercent,
                    trailingStepPercent = p.TrailingStepPercent,
                    lastTrailingUpdateAt = p.LastTrailingUpdateAt,
                    snapshotTakenAt = p.SnapshotTakenAt,
                    initialTakeProfitPrice = p.InitialTakeProfitPrice,
                    snapshotTP2 = p.SnapshotTP2,
                    snapshotTP3 = p.SnapshotTP3,
                    snapshotRating = p.SnapshotRating,
                    stopLossReason = p.StopLossReason,
                    snapshotHasBOS = p.SnapshotHasBOS,
                    snapshotHasCHoCH = p.SnapshotHasCHoCH,
                    snapshotHasFVG = p.SnapshotHasFVG,
                    snapshotTrendDirection = p.SnapshotTrendDirection,
                    partialSellAtTP1Percent = p.PartialSellAtTP1Percent,
                    tp1PartialSoldAt = p.TP1PartialSoldAt
                }),
                orders = _orderExecutor.GetOrders(userId).Select(o => new
                {
                    id = o.Id,
                    symbol = o.Symbol,
                    side = o.Side.ToString(),
                    type = o.Type.ToString(),
                    price = o.LimitPrice ?? o.ExecutedPrice,
                    qty = o.Quantity,
                    status = o.Status.ToString(),
                    rationale = o.Rationale,
                    isLadder = o.IsLadderOrder,
                    stage = o.LadderStage,
                    executedAt = o.ExecutedAt,
                    createdAt = o.CreatedAt
                }),
                recentTrades = recentTrades.Select(t => new
                {
                    symbol = t.Symbol,
                    side = t.Side.ToString(),
                    quantity = t.Quantity,
                    entryPrice = t.EntryPrice,
                    exitPrice = t.ExitPrice,
                    realizedPnL = t.RealizedPnL,
                    realizedPnLPercent = t.RealizedPnLPercent,
                    commission = t.Commission,
                    closedAt = t.ClosedAt,
                    duration = t.Duration.ToString(@"hh\:mm\:ss"),
                    closeReason = t.CloseReason ?? "MANUAL"
                }),
                stats = new
                {
                    totalTrades = stats.TotalTrades,
                    winningTrades = stats.WinningTrades,
                    losingTrades = stats.LosingTrades,
                    winRate = stats.WinRate,
                    totalPnL = stats.TotalPnL,
                    totalProfit = stats.TotalProfit,
                    totalLoss = stats.TotalLoss,
                    averagePnL = stats.AveragePnL,
                    bestTrade = stats.BestTrade,
                    worstTrade = stats.WorstTrade,
                    averageDuration = stats.AverageDuration.ToString(@"hh\:mm\:ss"),
                    totalCommission = stats.TotalCommission,
                    maxDrawdown = stats.MaxDrawdown,
                    currentWinStreak = stats.CurrentWinStreak,
                    currentLossStreak = stats.CurrentLossStreak,
                    maxWinStreak = stats.MaxWinStreak,
                    maxLossStreak = stats.MaxLossStreak
                },
                riskSummary = new
                {
                    openPositionCount,
                    maxOpenPositions,
                    canOpenNewPosition = openPositionCount < maxOpenPositions,
                    todayRealizedLossUsdt = -todayRealizedLossMagnitude,
                    unrealizedLossOpenPositionsUsdt,
                    dailyLossLimitUsdt = limitUsdt,
                    dailyLossLimitPercentOfBalance = limitPct,
                    isDailyLossLimitExceeded,
                    remainingLossBudgetUsdt,
                    estimatedRemainingTrades,
                    currentDrawdownPercent = Math.Round(currentDrawdownPercent, 2),
                    maxDrawdownAllowedPercent,
                    isDrawdownLimitExceeded
                }
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetPortfolio failed for {UserId}", userId);
            return Json(new { success = false, error = ex.Message, timestamp = timestamp });
        }
    }

    #region Log (Alım/Satım/Kademe takip)

    /// <summary>Log sayfası için filtreli ve sayfalanmış kayıtlar.</summary>
    [HttpGet]
    public IActionResult GetLogEntries(
        [FromQuery] string userId = "demo_user",
        [FromQuery] string? fromUtc = null,
        [FromQuery] string? toUtc = null,
        [FromQuery] string? eventType = null,
        [FromQuery] string? symbol = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 100)
    {
        take = Math.Clamp(take, 1, 500);
        DateTime? from = null;
        DateTime? to = null;
        if (!string.IsNullOrWhiteSpace(fromUtc) && DateTime.TryParse(fromUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var f))
            from = f;
        if (!string.IsNullOrWhiteSpace(toUtc) && DateTime.TryParse(toUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var t))
            to = t;
        var entries = _tradingLog.GetEntries(userId, from, to, eventType, symbol, skip, take);
        var total = _tradingLog.GetCount(userId, from, to, eventType, symbol);
        return Json(new
        {
            success = true,
            entries = entries.Select(e => new
            {
                e.Id,
                timestampUtc = e.TimestampUtc,
                e.UserId,
                e.EventType,
                e.Symbol,
                e.Title,
                e.Reason,
                e.Explanation,
                e.CalculationSummary,
                e.DetailJson,
                e.Side,
                e.Quantity,
                e.Price,
                e.Price2,
                e.Price3,
                e.OldValue,
                e.NewValue,
                e.OldValueLabel,
                e.NewValueLabel,
                e.Rating,
                e.Score,
                e.PositionId,
                e.OrderId,
                e.CloseReason,
                e.Extra
            }),
            total,
            skip,
            take
        });
    }

    /// <summary>Alım/satım log sayfası: İşlem yapılan coinlerin mükerrersiz listesi (coin adına tıklanınca modal için).</summary>
    [HttpGet]
    public IActionResult GetLogSymbols(
        [FromQuery] string userId = "demo_user",
        [FromQuery] string? fromUtc = null,
        [FromQuery] string? toUtc = null)
    {
        DateTime? from = null;
        DateTime? to = null;
        if (!string.IsNullOrWhiteSpace(fromUtc) && DateTime.TryParse(fromUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var f))
            from = f;
        if (!string.IsNullOrWhiteSpace(toUtc) && DateTime.TryParse(toUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var t))
            to = t;
        var symbolsFromLog = _tradingLog.GetUniqueSymbols(userId, from, to);
        var trades = _tradeHistory.GetTrades(userId);
        var set = new HashSet<string>(symbolsFromLog, StringComparer.OrdinalIgnoreCase);
        foreach (var tr in trades)
        {
            if (!string.IsNullOrEmpty(tr.Symbol))
                set.Add(tr.Symbol.Trim().ToUpperInvariant());
        }
        var symbols = set.OrderBy(s => s).ToList();
        return Json(new { success = true, symbols });
    }

    /// <summary>Bir sembol için neden kar/zarar edildiğine dair algoritma tabanlı derin rapor (log + trade history).</summary>
    [HttpGet]
    public IActionResult GetSymbolReport(
        [FromQuery] string userId = "demo_user",
        [FromQuery] string? symbol = null)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return Json(new { success = false, error = "Symbol required." });
        symbol = symbol.Trim().ToUpperInvariant();
        var entries = _tradingLog.GetEntries(userId, null, null, null, symbol, 0, 500);
        var allTrades = _tradeHistory.GetTrades(userId);
        var trades = allTrades.Where(t => string.Equals(t.Symbol, symbol, StringComparison.OrdinalIgnoreCase)).OrderByDescending(t => t.ClosedAt).ToList();
        var report = BuildSymbolReport(symbol, entries, trades);
        return Json(new
        {
            success = true,
            symbol,
            entries = entries.Select(e => new
            {
                e.Id,
                timestampUtc = e.TimestampUtc,
                e.EventType,
                e.Symbol,
                e.Title,
                e.Reason,
                e.Explanation,
                e.CalculationSummary,
                e.Side,
                e.Quantity,
                e.Price,
                e.Rating,
                e.Score,
                e.CloseReason
            }),
            trades = trades.Select(t => new
            {
                t.Id,
                t.EntryPrice,
                t.ExitPrice,
                t.Quantity,
                t.RealizedPnL,
                t.RealizedPnLPercent,
                t.CloseReason,
                t.ClosedAt,
                t.OpenedAt,
                durationHours = t.Duration.TotalHours,
                t.IsWinner
            }),
            report
        });
    }

    /// <summary>Projedeki matematiksel sabitler (K1, K2, R:R, ATR, trailing vb.) kullanarak neden kar/zarar raporu üretir.</summary>
    private static object BuildSymbolReport(string symbol, List<TradingLogEntry> entries, List<TradeRecord> trades)
    {
        var whyProfit = new List<string>();
        var whyLoss = new List<string>();
        var summary = new List<string>();
        var alimEntries = entries.Where(e => string.Equals(e.EventType, "ALIM", StringComparison.OrdinalIgnoreCase)).OrderBy(e => e.TimestampUtc).ToList();
        var satimEntries = entries.Where(e => e.EventType != null && (e.EventType.IndexOf("SATIM", StringComparison.OrdinalIgnoreCase) >= 0 || e.EventType.IndexOf("SL_TETIKLENDI", StringComparison.OrdinalIgnoreCase) >= 0 || e.EventType.IndexOf("TP_TETIKLENDI", StringComparison.OrdinalIgnoreCase) >= 0)).OrderBy(e => e.TimestampUtc).ToList();

        summary.Add($"Sembol: {symbol}. Toplam kapanan işlem: {trades.Count}. Alım log kaydı: {alimEntries.Count}, Satım/SL/TP kaydı: {satimEntries.Count}.");
        summary.Add($"Algoritma sabitleri: K1 (SL ATR çarpanı) = {TradingBotConstants.K1Min}–{TradingBotConstants.K1Normal}–{TradingBotConstants.K1HighVol}, K2 (TP ATR çarpanı) = {TradingBotConstants.K2LowVol}–{TradingBotConstants.K2Normal}–{TradingBotConstants.K2HighVol}. Min risk/ödül oranı = {TradingBotConstants.MinRewardRiskRatio}:1. Trailing aktivasyon %{TradingBotConstants.TrailingActivationPercent}, zirveden %{TradingBotConstants.TrailingPercentBelowPeak} aşağı.");

        foreach (var t in trades)
        {
            bool isWin = t.IsWinner;
            string closeReason = (t.CloseReason ?? "").ToUpperInvariant();
            decimal pct = t.RealizedPnLPercent;
            string durationStr = t.Duration.TotalHours >= 1 ? $"{t.Duration.TotalHours:F1} saat" : $"{t.Duration.TotalMinutes:F0} dk";

            if (isWin)
            {
                whyProfit.Add($"[{t.ClosedAt:yyyy-MM-dd HH:mm}] Kâr: +{t.RealizedPnL:F2} USDT (%{pct:F2}). Kapanış nedeni: {t.CloseReason}. Giriş {t.EntryPrice:F4} → Çıkış {t.ExitPrice:F4}. Süre: {durationStr}. Risk/ödül tasarımı (K2/K1 ≥ {TradingBotConstants.MinRewardRiskRatio}) TP hedefine ulaşıldığında veya trailing ile kâr kilidlendi.");
                whyProfit.Add($"Matematik: Çıkış fiyatı girişin üzerinde; hedef (TP veya trailing) tetiklenmiş. Komisyon düşüldükten sonra net kâr = {t.RealizedPnL:F2} USDT.");
            }
            else
            {
                whyLoss.Add($"[{t.ClosedAt:yyyy-MM-dd HH:mm}] Zarar: {t.RealizedPnL:F2} USDT (%{pct:F2}). Kapanış nedeni: {t.CloseReason}. Giriş {t.EntryPrice:F4} → Çıkış {t.ExitPrice:F4}. Süre: {durationStr}.");
                if (closeReason.Contains("STOP_LOSS") || closeReason.Contains("SL"))
                    whyLoss.Add($"Neden zarar: Stop loss (SL) tetiklendi. Algoritma SL'yi K1×ATR ile giriş altında konumlandırır (K1 min {TradingBotConstants.K1Min}). Fiyat bu seviyeye indi; piyasa ters yönde hareket etti. Bu, risk yönetiminin tasarım gereği çalıştığını gösterir: kayıp sınırlı tutuldu.");
                else
                    whyLoss.Add($"Neden zarar: Çıkış fiyatı girişin altında. Olası nedenler: manuel kapanış, acil çıkış veya trailing sonrası geri çekilme. Süre kısa ise volatilite veya yanlış zamanlama etkili olabilir.");
            }
        }

        if (whyProfit.Count == 0 && whyLoss.Count == 0 && trades.Count == 0)
        {
            whyProfit.Add("Henüz bu sembolle kapanmış işlem yok. Sadece log kayıtları (alım/kademe/SL-TP atama) mevcut.");
            var firstAlim = alimEntries.FirstOrDefault();
            if (firstAlim != null)
            {
                var exp = firstAlim.Explanation ?? "";
                summary.Add($"İlk alım kaydı: {firstAlim.TimestampUtc:yyyy-MM-dd HH:mm}. Neden: {firstAlim.Reason}. {(exp.Length > 0 ? exp : "")}");
            }
        }

        var logSnippets = new List<string>();
        foreach (var e in entries.Take(50))
        {
            if (!string.IsNullOrEmpty(e.Explanation))
                logSnippets.Add($"[{e.EventType}] {e.Title}: {e.Explanation}");
            else if (!string.IsNullOrEmpty(e.Reason))
                logSnippets.Add($"[{e.EventType}] {e.Reason}");
        }

        return new
        {
            summary = summary,
            whyProfit = whyProfit,
            whyLoss = whyLoss,
            logSnippets = logSnippets,
            constantsUsed = new
            {
                k1Min = TradingBotConstants.K1Min,
                k1Normal = TradingBotConstants.K1Normal,
                k2Normal = TradingBotConstants.K2Normal,
                minRewardRiskRatio = TradingBotConstants.MinRewardRiskRatio,
                trailingActivationPercent = TradingBotConstants.TrailingActivationPercent,
                ladderStage2AtrMult = TradingBotConstants.LadderStage2AtrMult,
                ladderStage3AtrMult = TradingBotConstants.LadderStage3AtrMult
            }
        };
    }

    #endregion

    /// <summary>API: Cüzdan oluştur.</summary>
    [HttpPost]
    public IActionResult CreateWallet([FromBody] CreateWalletRequest request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            if (request == null)
                return Json(new { success = false, error = "Request body required.", timestamp });

            var userId = request.UserId ?? "demo_user";
            decimal initialBalance = request.InitialBalance ?? 10000m;
            if (initialBalance < 0)
                return Json(new { success = false, error = "InitialBalance must be >= 0.", timestamp });

            var wallet = _walletService.GetWallet(userId);
            if (wallet == null)
                wallet = _walletService.CreateWallet(userId, initialBalance);

            return Json(new { success = true, message = "OK", timestamp, wallet });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "CreateWallet failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Bekleyen tüm emirleri iptal et. Bakiye güncellenir (bekleyen alım yapılmadığı için ek bakiye değişmez).</summary>
    [HttpPost]
    public IActionResult CancelPendingOrders([FromQuery] string userId = "demo_user")
    {
        try
        {
            if (string.IsNullOrWhiteSpace(userId)) userId = "demo_user";
            int count = _orderExecutor.CancelPendingOrders(userId);
            return Json(new { success = true, message = count > 0 ? $"{count} bekleyen emir iptal edildi." : "İptal edilecek bekleyen emir yok.", cancelledCount = count });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "CancelPendingOrders failed.");
            return Json(new { success = false, error = ex.Message });
        }
    }

    #endregion

    #region Scanner / Execute endpoints

    /// <summary>API: Gerçek zamanlı fiyat bilgisi (AJAX için).</summary>
    [HttpGet]
    public async Task<IActionResult> GetLiveData(string symbol = "BTCUSDT")
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            if (!ValidateSymbol(symbol, out string? symbolError))
                return Json(new { success = false, error = symbolError ?? "Invalid symbol.", timestamp });

            var ticker = await _binanceClient.Get24hTickerAsync(symbol).ConfigureAwait(false);
            return Json(new
            {
                success = true,
                symbol = ticker.Symbol,
                price = ticker.LastPrice,
                change = ticker.PriceChangePercent,
                high = ticker.HighPrice,
                low = ticker.LowPrice,
                volume = ticker.QuoteVolume,
                timestamp = timestamp
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetLiveData failed for {Symbol}", symbol);
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Tüm coinlerin listesi.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAllTickers()
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            var tickers = await _binanceClient.Get24hTickerAsync().ConfigureAwait(false);
            var usdtPairs = tickers
                .Where(t => t.Symbol.EndsWith("USDT", StringComparison.OrdinalIgnoreCase) && !t.Symbol.Contains("UP") && !t.Symbol.Contains("DOWN"))
                .OrderByDescending(t => t.QuoteVolume)
                .Take(100)
                .Select(t => new
                {
                    symbol = t.Symbol,
                    price = t.LastPrice,
                    change = t.PriceChangePercent,
                    volume = t.QuoteVolume,
                    high = t.HighPrice,
                    low = t.LowPrice
                });

            return Json(new { success = true, message = "OK", timestamp, data = usdtPairs });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetAllTickers failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Market tarama - Bellekteki hazır AI sonuçlarını döndürür.</summary>
    [HttpPost]
    public IActionResult ScanMarket([FromBody] ScanRequest request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            var results = _marketCache.GetTopAiCoins();
            return Json(new
            {
                success = true,
                message = "OK",
                timestamp = timestamp,
                scannedCount = 200,
                foundCount = results.Count,
                results = results.Select(r => new
                {
                    symbol = r.Symbol,
                    currentPrice = r.CurrentPrice,
                    change24h = r.Change24h,
                    volume24h = r.Volume24h,
                    score = r.Score,
                    rationale = r.Rationale,
                    institutionalRating = r.InstitutionalRating,
                    detectedPatterns = r.DetectedPatterns,
                    isAboveCloud = r.IsAboveCloud,
                    isAboveCloud4h = r.IsAboveCloud4h,
                    pivot = r.PivotPoint,
                    pivotPoint = r.PivotPoint,
                    s1 = r.Support1,
                    r1 = r.Resistance1,
                    support1 = r.Support1,
                    resistance1 = r.Resistance1,
                    zScore = r.ZScore,
                    r2 = r.R2,
                    ev = r.ExpectedValue,
                    dw = r.DurbinWatson,
                    kelly = r.KellyFraction,
                    quantity = r.RecommendedQuantity,
                    execType = r.ExecutionType,
                    nATR = r.nATR,
                    divScore = r.DivergenceScore,
                    score1m = r.Score1m,
                    score5m = r.Score5m,
                    score1h = r.Score1h,
                    score4h = r.Score4h,
                    adx = r.ADX,
                    stopLoss = r.StopLoss,
                    takeProfit = r.TakeProfit,
                    passesFilters = r.PassesFilters,
                    regimeType = r.RegimeType,
                    hasBOS = r.HasBOS,
                    hasCHoCH = r.HasCHoCH,
                    hasFVG = r.HasFVG,
                    hasOrderBlock = r.HasOrderBlock,
                    fvgStrength = r.FVGStrength,
                    isTradeable = r.IsTradeable,
                    rejectReason = r.RejectReason,
                    suggestedEntryType = r.SuggestedEntryType,
                    riskScore = r.RiskScore,
                    volatilityScore = r.VolatilityScore,
                    liquidityScore = r.LiquidityScore,
                    trendStrengthScore = r.TrendStrengthScore,
                    rationaleSummary = r.RationaleSummary,
                    institutionalRationale = r.InstitutionalRationale,
                    ladderStagePrices = r.LadderStagePrices,
                    timestamp = DateTime.Now.ToString("HH:mm:ss")
                }),
                scanTime = _marketCache.LastAiScanTime.ToString("HH:mm:ss")
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "ScanMarket failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Sadece verilen sembolleri tarar (Spot eşleşen ek tarama). Scanner ile aynı analiz; anlık güncel değer döner.</summary>
    [HttpPost]
    public async Task<IActionResult> ScanSymbols([FromBody] ScanSymbolsRequest? request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            var symbols = request?.Symbols?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim().ToUpperInvariant())
                .Distinct()
                .ToList() ?? new List<string>();
            if (symbols.Count == 0)
                return Json(new { success = true, message = "No symbols to scan.", timestamp, results = Array.Empty<object>() });

            var results = await _marketScanner.ScanSymbolsAsync(symbols).ConfigureAwait(false);
            var mapped = results
                .Where(r => r != null && !string.IsNullOrWhiteSpace(r.Symbol))
                .Select(r => MapAnalysisToResult(r!))
                .ToList();

            return Json(new
            {
                success = true,
                message = "OK",
                timestamp,
                scannedCount = symbols.Count,
                foundCount = mapped.Count,
                results = mapped,
                scanTime = DateTime.Now.ToString("HH:mm:ss")
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "ScanSymbols failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    private static object MapAnalysisToResult(CoinAnalysis r)
    {
        return new
        {
            symbol = r.Symbol,
            currentPrice = r.CurrentPrice,
            change24h = r.Change24h,
            volume24h = r.Volume24h,
            score = r.Score,
            rationale = r.Rationale,
            institutionalRating = r.InstitutionalRating,
            detectedPatterns = r.DetectedPatterns,
            isAboveCloud = r.IsAboveCloud,
            isAboveCloud4h = r.IsAboveCloud4h,
            pivot = r.PivotPoint,
            pivotPoint = r.PivotPoint,
            s1 = r.Support1,
            r1 = r.Resistance1,
            support1 = r.Support1,
            resistance1 = r.Resistance1,
            zScore = r.ZScore,
            r2 = r.R2,
            ev = r.ExpectedValue,
            dw = r.DurbinWatson,
            kelly = r.KellyFraction,
            quantity = r.RecommendedQuantity,
            execType = r.ExecutionType,
            nATR = r.nATR,
            divScore = r.DivergenceScore,
            score1m = r.Score1m,
            score5m = r.Score5m,
            score1h = r.Score1h,
            score4h = r.Score4h,
            adx = r.ADX,
            stopLoss = r.StopLoss,
            takeProfit = r.TakeProfit,
            passesFilters = r.PassesFilters,
            regimeType = r.RegimeType,
            hasBOS = r.HasBOS,
            hasCHoCH = r.HasCHoCH,
            hasFVG = r.HasFVG,
            hasOrderBlock = r.HasOrderBlock,
            fvgStrength = r.FVGStrength,
            isTradeable = r.IsTradeable,
            rejectReason = r.RejectReason,
            suggestedEntryType = r.SuggestedEntryType,
            riskScore = r.RiskScore,
            volatilityScore = r.VolatilityScore,
            liquidityScore = r.LiquidityScore,
            trendStrengthScore = r.TrendStrengthScore,
            rationaleSummary = r.RationaleSummary,
            institutionalRationale = r.InstitutionalRationale,
            ladderStagePrices = r.LadderStagePrices,
            timestamp = DateTime.Now.ToString("HH:mm:ss")
        };
    }

    /// <summary>API: Hızlı AlSat Analizi - Her sembol için 30 dakika içinde düşüş/çıkış ihtimali ve tahmini yüzde (5m klines + orderbook).</summary>
    [HttpPost]
    public async Task<IActionResult> GetFastAlSatAnalysis([FromBody] ScanSymbolsRequest? request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            var symbols = request?.Symbols?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();
            if (symbols == null || symbols.Count == 0)
            {
                List<MaskAL.Domain.TradingBot.Models.Ticker>? tickers;
                try
                {
                    tickers = await _binanceClient.Get24hTickerAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Error, ex, "GetFastAlSatAnalysis: Get24hTickerAsync failed.");
                    return Json(new { success = false, error = "Piyasa listesi alınamadı: " + ex.Message, timestamp, results = Array.Empty<object>() });
                }
                symbols = (tickers ?? new List<MaskAL.Domain.TradingBot.Models.Ticker>())
                    .Where(t => t != null && t.Symbol.EndsWith("USDT", StringComparison.OrdinalIgnoreCase) && !t.Symbol.Contains("UP") && !t.Symbol.Contains("DOWN"))
                    .OrderByDescending(t => t.QuoteVolume)
                    .Take(80)
                    .Select(t => t.Symbol)
                    .ToList();
            }
            if (symbols.Count == 0)
                return Json(new { success = true, message = "No symbols.", timestamp, results = Array.Empty<object>() });

            int windowMinutes = request?.WindowMinutes ?? 30;
            int[] allowed = { 5, 10, 15, 30, 45, 60, 120, 240, 360, 480, 600, 720, 1440 };
            if (Array.IndexOf(allowed, windowMinutes) < 0) windowMinutes = 30;

            var results = new List<object>();
            var semaphore = new SemaphoreSlim(4, 4);
            var tasks = symbols.Select(async symbol =>
            {
                await semaphore.WaitAsync().ConfigureAwait(false);
                try
                {
                    var result = await _fastAlSatService.AnalyzeAsync(symbol, windowMinutes).ConfigureAwait(false);
                    if (result == null) return null;
                    var item = new
                    {
                        symbol = result.Symbol,
                        currentPrice = result.CurrentPrice,
                        change24h = result.Change24hPct,
                        probDown30m = result.ProbDown30m,
                        probUp30m = result.ProbUp30m,
                        expectedDownPct = result.ExpectedDownPct,
                        expectedUpPct = result.ExpectedUpPct,
                        volatilityPct = result.VolatilityPct,
                        momentumPct = result.MomentumPct,
                        orderBookImbalance = result.OrderBookImbalance,
                        orderBookPressure = result.OrderBookPressure,
                        rating = result.Rating,
                        rationale = result.Rationale,
                        dataSourcesUsed = result.DataSourcesUsed ?? new List<string>(),
                        detailedRationale = result.DetailedRationale,
                        fundingRatePct = result.FundingRatePct,
                        openInterest = result.OpenInterest,
                        buyVolumeRecent = result.BuyVolumeRecent,
                        sellVolumeRecent = result.SellVolumeRecent,
                        timestamp = result.Timestamp
                    };
                    try { await _hubContext.Clients.All.SendAsync("ReceiveFastAlSatItem", item).ConfigureAwait(false); } catch { /* best effort */ }
                    return item;
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Warning, ex, "FastAlSat failed for {Symbol}", symbol);
                    return null;
                }
                finally
                {
                    semaphore.Release();
                }
            });
            var items = await Task.WhenAll(tasks).ConfigureAwait(false);
            foreach (var item in items.Where(x => x != null))
                results.Add(item!);

            return Json(new
            {
                success = true,
                message = "OK",
                timestamp,
                scannedCount = symbols.Count,
                foundCount = results.Count,
                results,
                scanTime = DateTime.Now.ToString("HH:mm:ss")
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetFastAlSatAnalysis failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: 30 dakika geriye backtest — Canlı taramayla AYNI algoritma ve AYNI sembol listesi; veriler 30 dk önce. Bulunan tüm coinler için "30 dk önce alsaydık % ne kazanır/kaybederdik" sonucu.</summary>
    [HttpPost]
    public async Task<IActionResult> GetFastAlSatBacktest([FromBody] ScanSymbolsRequest? request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            // Canlı taramayla birebir aynı sembol listesi (hacimce ilk 30 USDT)
            var symbols = request?.Symbols?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();
            if (symbols == null || symbols.Count == 0)
            {
                List<MaskAL.Domain.TradingBot.Models.Ticker>? tickers;
                try
                {
                    tickers = await _binanceClient.Get24hTickerAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Error, ex, "GetFastAlSatBacktest: Get24hTickerAsync failed.");
                    return Json(new { success = false, error = "Piyasa listesi alınamadı: " + ex.Message, timestamp, results = Array.Empty<object>() });
                }
                symbols = (tickers ?? new List<MaskAL.Domain.TradingBot.Models.Ticker>())
                    .Where(t => t != null && t.Symbol.EndsWith("USDT", StringComparison.OrdinalIgnoreCase) && !t.Symbol.Contains("UP") && !t.Symbol.Contains("DOWN"))
                    .OrderByDescending(t => t.QuoteVolume)
                    .Take(30)
                    .Select(t => t.Symbol)
                    .ToList();
            }
            if (symbols.Count == 0)
                return Json(new { success = true, message = "No symbols.", timestamp, results = Array.Empty<object>() });

            int lookback = request?.LookbackMinutes ?? 30;
            lookback = new[] { 15, 30, 45, 60, 120, 240, 360, 480, 600, 720, 1440 }.Contains(lookback)
                ? lookback
                : 30;
            string lookbackLabel = lookback < 60 ? $"{lookback} dk" : (lookback == 60 ? "1 saat" : $"{lookback / 60} saat");

            var results = new List<object>();
            var semaphore = new SemaphoreSlim(4, 4);
            var tasks = symbols.Select(async symbol =>
            {
                await semaphore.WaitAsync().ConfigureAwait(false);
                try
                {
                    var result = await _fastAlSatService.AnalyzeAsOfLookbackAsync(symbol, lookback).ConfigureAwait(false);
                    if (result == null) return null;

                    decimal priceAgo = result.CurrentPrice;
                    if (priceAgo <= 0) return null;

                    decimal currentPrice;
                    try
                    {
                        var ticker = await _binanceClient.Get24hTickerAsync(symbol).ConfigureAwait(false);
                        currentPrice = ticker?.LastPrice ?? 0;
                    }
                    catch
                    {
                        currentPrice = 0;
                    }
                    if (currentPrice <= 0) return null;

                    decimal actualReturnPct = Math.Round((currentPrice - priceAgo) / priceAgo * 100m, 2);
                    bool wouldHaveGained = actualReturnPct > 0;
                    bool wouldHaveLost = actualReturnPct < 0;
                    string summaryText = wouldHaveGained
                        ? $"{lookbackLabel} önce alsaydık: +{actualReturnPct:F2}% kazanç"
                        : (wouldHaveLost ? $"{lookbackLabel} önce alsaydık: {actualReturnPct:F2}% kayıp" : $"{lookbackLabel} önce alsaydık: değişim yok");

                    string algorithmSaid = result.ProbUp30m >= 50 ? "Çıkış" : "Düşüş";

                    string karZararAciklamasi;
                    if (wouldHaveGained)
                    {
                        if (algorithmSaid == "Çıkış")
                            karZararAciklamasi = $"Kar: {lookbackLabel} önce fiyat {priceAgo:F4} idi, şu an {currentPrice:F4}. Algoritma o an Çıkış ({result.Rating}) öneriyordu (momentum %{result.MomentumPct:F2}, volatilite %{result.VolatilityPct:F2}). Gerçek getiri: +{actualReturnPct:F2}% — sinyal doğru (çıkış beklentisi gerçekleşti).";
                        else
                            karZararAciklamasi = $"Kar (fırsat kaçırıldı): {lookbackLabel} önce fiyat {priceAgo:F4} idi, şu an {currentPrice:F4}. Algoritma o an Düşüş ({result.Rating}) öneriyordu (momentum %{result.MomentumPct:F2}, volatilite %{result.VolatilityPct:F2}). Gerçek getiri: +{actualReturnPct:F2}% — sinyal yanlış; algoritma düşüş dedi ama fiyat yükseldi. Zayıf momentum eşiği veya 1h trend gözden geçirilmeli.";
                    }
                    else if (wouldHaveLost)
                    {
                        if (algorithmSaid == "Çıkış")
                            karZararAciklamasi = $"Zarar: {lookbackLabel} önce fiyat {priceAgo:F4} idi, şu an {currentPrice:F4}. Algoritma o an Çıkış ({result.Rating}) öneriyordu (momentum %{result.MomentumPct:F2}, volatilite %{result.VolatilityPct:F2}). Gerçek getiri: {actualReturnPct:F2}% — sinyal yanlış; çıkış beklentisi tutmadı. Giriş zamanı veya trend filtresi iyileştirilebilir.";
                        else
                            karZararAciklamasi = $"Zarar: {lookbackLabel} önce fiyat {priceAgo:F4} idi, şu an {currentPrice:F4}. Algoritma o an Düşüş ({result.Rating}) öneriyordu (momentum %{result.MomentumPct:F2}, volatilite %{result.VolatilityPct:F2}). Gerçek getiri: {actualReturnPct:F2}% — sinyal doğru (düşüş beklentisi gerçekleşti; alım yapılmamalıydı).";
                    }
                    else
                        karZararAciklamasi = $"Değişim yok: {lookbackLabel} önce fiyat {priceAgo:F4}, şu an {currentPrice:F4}. Algoritma o an {algorithmSaid} ({result.Rating}). Getiri %0 — nötr sonuç.";

                    var item = new
                    {
                        symbol = result.Symbol,
                        lookbackMinutes = lookback,
                        lookbackLabel,
                        priceAgo,
                        currentPrice,
                        actualReturnPct,
                        algorithmProbUp30m = result.ProbUp30m,
                        algorithmProbDown30m = result.ProbDown30m,
                        algorithmRating = result.Rating,
                        algorithmSaid,
                        algorithmMomentumPct = result.MomentumPct,
                        algorithmVolatilityPct = result.VolatilityPct,
                        orderBookImbalance = result.OrderBookImbalance,
                        wouldHaveGained,
                        wouldHaveLost,
                        summaryText,
                        karZararAciklamasi,
                        rationale = result.Rationale,
                        detailedRationale = result.DetailedRationale,
                        expectedUpPct = result.ExpectedUpPct,
                        expectedDownPct = result.ExpectedDownPct,
                        dataSourcesUsed = result.DataSourcesUsed ?? new List<string>(),
                        timestamp = result.Timestamp
                    };
                    try { await _hubContext.Clients.All.SendAsync("ReceiveFastAlSatBacktestItem", item).ConfigureAwait(false); } catch { /* best effort */ }
                    return item;
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Warning, ex, "FastAlSatBacktest failed for {Symbol}", symbol);
                    return null;
                }
                finally
                {
                    semaphore.Release();
                }
            });
            var items = await Task.WhenAll(tasks).ConfigureAwait(false);
            foreach (var item in items.Where(x => x != null))
                results.Add(item!);

            return Json(new
            {
                success = true,
                message = "OK",
                timestamp,
                scannedCount = symbols.Count,
                foundCount = results.Count,
                results,
                scanTime = DateTime.Now.ToString("HH:mm:ss")
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetFastAlSatBacktest failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Tüm coinler — zaman dilimine göre gerçekten yükselen/düşen coinler ve nedenleri (algoritma yok, ham veri). Buldukça SignalR ile gönderilir.</summary>
    [HttpPost]
    public async Task<IActionResult> GetAllCoinsRawMoveAnalysis([FromBody] ScanSymbolsRequest? request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            var symbols = request?.Symbols?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();
            if (symbols == null || symbols.Count == 0)
            {
                List<Ticker>? tickers;
                try
                {
                    tickers = await _binanceClient.Get24hTickerAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Error, ex, "GetAllCoinsRawMoveAnalysis: Get24hTickerAsync failed.");
                    return Json(new { success = false, error = "Piyasa listesi alınamadı: " + ex.Message, timestamp, results = Array.Empty<object>() });
                }
                symbols = (tickers ?? new List<Ticker>())
                    .Where(t => t != null && t.Symbol.EndsWith("USDT", StringComparison.OrdinalIgnoreCase) && !t.Symbol.Contains("UP") && !t.Symbol.Contains("DOWN"))
                    .OrderByDescending(t => t.QuoteVolume)
                    .Take(100)
                    .Select(t => t.Symbol)
                    .ToList();
            }
            if (symbols.Count == 0)
                return Json(new { success = true, message = "No symbols.", timestamp, results = Array.Empty<object>() });

            int lookback = request?.LookbackMinutes ?? 30;
            lookback = new[] { 5, 10, 15, 30, 45, 60, 120, 240, 360, 480, 600, 720, 1440 }.Contains(lookback) ? lookback : 30;
            string lookbackLabel = lookback < 60 ? $"{lookback} dk" : (lookback == 60 ? "1 saat" : $"{lookback / 60} saat");

            var results = new List<object>();
            var semaphore = new SemaphoreSlim(6, 6);
            var tasks = symbols.Select(async symbol =>
            {
                await semaphore.WaitAsync().ConfigureAwait(false);
                try
                {
                    var raw = await _fastAlSatService.GetRawLookbackMetricsAsync(symbol, lookback).ConfigureAwait(false);
                    if (raw == null || raw.PriceAgo <= 0) return null;

                    decimal currentPrice = 0;
                    try
                    {
                        var ticker = await _binanceClient.Get24hTickerAsync(symbol).ConfigureAwait(false);
                        currentPrice = ticker?.LastPrice ?? 0;
                    }
                    catch { }
                    if (currentPrice <= 0) return null;

                    decimal actualReturnPct = Math.Round((currentPrice - raw.PriceAgo) / raw.PriceAgo * 100m, 2);
                    decimal absReturn = Math.Abs(actualReturnPct);
                    string moveStrength = absReturn >= 2m ? "A" : (absReturn >= 0.5m ? "B" : "C");
                    string nedenText = actualReturnPct >= 0
                        ? "Yükselme nedenleri (o an): " + raw.Rationale
                        : "Düşme nedenleri (o an): " + raw.Rationale;

                    var item = new
                    {
                        symbol = raw.Symbol,
                        lookbackLabel,
                        lookbackMinutes = lookback,
                        priceAgo = raw.PriceAgo,
                        currentPrice,
                        actualReturnPct,
                        momentum5mPct = raw.Momentum5mPct,
                        momentum1mPct = raw.Momentum1mPct,
                        volatilityPct = raw.VolatilityPct,
                        momentum1hPct = raw.Momentum1hPct,
                        moveStrength,
                        nedenText,
                        rationale = raw.Rationale
                    };
                    try { await _hubContext.Clients.All.SendAsync("ReceiveRawMarketMoveItem", item).ConfigureAwait(false); } catch { /* best effort */ }
                    return item;
                }
                catch (Exception ex)
                {
                    SafeLog(LogLevel.Warning, ex, "GetAllCoinsRawMoveAnalysis failed for {Symbol}", symbol);
                    return null;
                }
                finally
                {
                    semaphore.Release();
                }
            });
            var items = await Task.WhenAll(tasks).ConfigureAwait(false);
            foreach (var item in items.Where(x => x != null))
                results.Add(item!);

            return Json(new { success = true, message = "OK", timestamp, scannedCount = symbols.Count, foundCount = results.Count, results });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetAllCoinsRawMoveAnalysis failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Kaldıraç türevleri (Futures USDT-M) 24h ticker. Scanner (spot) ile karşılaştırma için.</summary>
    [HttpPost]
    public async Task<IActionResult> GetFuturesTickers([FromBody] FuturesTickersRequest? request)
    {
        try
        {
            var tickers = await _binanceClient.Get24hFuturesTickerAsync().ConfigureAwait(false);
            var symbolsFilter = request?.Symbols?.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim().ToUpperInvariant()).ToHashSet();
            if (symbolsFilter != null && symbolsFilter.Count > 0)
                tickers = tickers.Where(t => symbolsFilter.Contains(t.Symbol)).ToList();
            else
                tickers = tickers.OrderByDescending(t => t.QuoteVolume).Take(300).ToList();

            return Json(new
            {
                success = true,
                tickers = tickers.Select(t => new
                {
                    symbol = t.Symbol,
                    lastPrice = t.LastPrice,
                    priceChangePercent = t.PriceChangePercent,
                    quoteVolume = t.QuoteVolume,
                    volume = t.Volume,
                    highPrice = t.HighPrice,
                    lowPrice = t.LowPrice
                }).ToList()
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetFuturesTickers failed.");
            return Json(new { success = false, error = ex.Message });
        }
    }

    /// <summary>API: Portfolio taraması başlat – sadece açık pozisyon + bekleyen emirdeki semboller taranır; SL/TP canlı güncellenir.</summary>
    [HttpPost]
    public IActionResult StartPortfolioScan([FromBody] PortfolioScanRequest? request)
    {
        var timestamp = DateTime.UtcNow;
        var userId = request?.UserId?.Trim() ?? "demo_user";
        if (string.IsNullOrEmpty(userId)) userId = "demo_user";

        var positions = _positionService.GetOpenPositions(userId);
        var orders = _orderExecutor.GetOrders(userId).Where(o => o.Status == OrderStatus.PENDING).ToList();
        var symbols = positions.Select(p => p.Symbol)
            .Concat(orders.Select(o => o.Symbol))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (symbols.Count == 0)
        {
            return Json(new { success = true, message = "No symbols to scan.", timestamp, symbolsScanned = 0 });
        }

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var scanner = scope.ServiceProvider.GetRequiredService<MarketScanner>();
                var orderExecutor = scope.ServiceProvider.GetRequiredService<OrderExecutor>();
                var positionService = scope.ServiceProvider.GetRequiredService<PositionService>();
                var hub = scope.ServiceProvider.GetRequiredService<IHubContext<TradingHub>>();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<TradingBotController>>();
                var opts = scope.ServiceProvider.GetRequiredService<IOptions<TradingBotOptions>>().Value;
                await RunPortfolioScanAsync(scanner, orderExecutor, positionService, hub, logger, userId, symbols, opts).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                SafeLog(LogLevel.Error, ex, "Portfolio scan background task failed.");
            }
        });

        return Json(new { success = true, message = "Portfolio scan started.", timestamp, symbolsToScan = symbols.Count });
    }

    private static async Task RunPortfolioScanAsync(MarketScanner scanner, OrderExecutor orderExecutor, PositionService positionService, IHubContext<TradingHub> hub, ILogger<TradingBotController> logger, string userId, List<string> symbols, TradingBotOptions? scanOpts = null)
    {
        int scanned = 0;
        int total = symbols.Count;
        scanner.OnCoinAnalyzed += async (symbol, isApproved, zScore, regSlope) =>
        {
            try
            {
                if (symbol == "__TOTAL__") return;
                scanned++;
                await hub.Clients.All.SendAsync("ReceivePortfolioScanProgress", new
                {
                    symbol,
                    isApproved,
                    zScore,
                    regSlope,
                    time = DateTime.Now.ToString("HH:mm:ss.fff"),
                    scanned,
                    total
                }).ConfigureAwait(false);
            }
            catch (Exception) { /* best effort */ }
        };

        try
        {
            int? portfolioParallelism = (scanOpts != null && scanOpts.ScanPortfolioParallelism > 0) ? scanOpts.ScanPortfolioParallelism : null;
            var results = await scanner.ScanSymbolsAsync(symbols, portfolioParallelism).ConfigureAwait(false);
            var changesList = new List<object>();
            foreach (var analysis in results)
            {
                if (string.IsNullOrWhiteSpace(analysis.Symbol)) continue;
                var symbol = analysis.Symbol;
                try
                {
                    var posBefore = positionService.GetPositionBySymbol(userId, symbol);
                    if (posBefore != null && PositionService.DetectDumpCondition(posBefore, analysis.CurrentPrice, analysis, analysis.OrderBookPressure))
                    {
                        await orderExecutor.ExecuteMarketOrderAsync(userId, symbol, OrderSide.SELL, posBefore.Quantity, null, "EMERGENCY_DUMP").ConfigureAwait(false);
                        logger.LogWarning("EMERGENCY_DUMP exit for {Symbol} (score/RSI/price risk).", symbol);
                        continue;
                    }
                    if (posBefore != null && !posBefore.SnapshotTakenAt.HasValue)
                        positionService.SetTradeSnapshotFromAnalysis(posBefore, analysis);

                    var ordersBefore = orderExecutor.GetOrders(userId).Where(o => o.Symbol == symbol && o.Status == OrderStatus.PENDING && o.IsLadderOrder).ToList();
                    decimal? oldSL = posBefore?.StopLoss;
                    decimal? oldTP = posBefore?.TakeProfit;
                    decimal? oldStage2 = ordersBefore.FirstOrDefault(o => o.LadderStage == 2)?.LimitPrice;
                    decimal? oldStage3 = ordersBefore.FirstOrDefault(o => o.LadderStage == 3)?.LimitPrice;

                    orderExecutor.ApplyAnalysisToPosition(userId, symbol, analysis);
                    orderExecutor.ApplyAnalysisToPendingOrders(userId, symbol, analysis);

                    var posAfter = positionService.GetPositionBySymbol(userId, symbol);
                    var ordersAfter = orderExecutor.GetOrders(userId).Where(o => o.Symbol == symbol && o.Status == OrderStatus.PENDING && o.IsLadderOrder).ToList();
                    decimal? newSL = posAfter?.StopLoss;
                    decimal? newTP = posAfter?.TakeProfit;
                    decimal? newStage2 = ordersAfter.FirstOrDefault(o => o.LadderStage == 2)?.LimitPrice;
                    decimal? newStage3 = ordersAfter.FirstOrDefault(o => o.LadderStage == 3)?.LimitPrice;

                    var symbolChanges = new List<object>();
                    if (oldSL.HasValue && newSL.HasValue && oldSL.Value != newSL.Value)
                        symbolChanges.Add(new { type = "PositionSL", label = "Stop Loss", oldValue = oldSL.Value, newValue = newSL.Value });
                    if (oldTP.HasValue && newTP.HasValue && oldTP.Value != newTP.Value)
                        symbolChanges.Add(new { type = "PositionTP", label = "Take Profit", oldValue = oldTP.Value, newValue = newTP.Value });
                    if (oldStage2.HasValue && newStage2.HasValue && oldStage2.Value != newStage2.Value)
                        symbolChanges.Add(new { type = "OrderStage2", label = "Kademe 2 limit emir", oldValue = oldStage2.Value, newValue = newStage2.Value });
                    if (oldStage3.HasValue && newStage3.HasValue && oldStage3.Value != newStage3.Value)
                        symbolChanges.Add(new { type = "OrderStage3", label = "Kademe 3 limit emir", oldValue = oldStage3.Value, newValue = newStage3.Value });
                    if (symbolChanges.Count > 0)
                        changesList.Add(new { symbol, before = new { sl = oldSL, tp = oldTP, stage2 = oldStage2, stage3 = oldStage3 }, changes = symbolChanges });
                }
                catch (Exception) { /* skip failed update */ }
            }

            var symbolRatings = results
                .Where(a => !string.IsNullOrWhiteSpace(a.Symbol))
                .Select(a => new { symbol = a.Symbol!.Trim().ToUpperInvariant(), institutionalRating = a.InstitutionalRating ?? "B" })
                .ToList();

            await hub.Clients.All.SendAsync("ReceivePortfolioScanProgress", new
            {
                symbol = "SYSTEM",
                isApproved = true,
                message = ">>> PORTFOLIO SCAN COMPLETED <<<",
                time = DateTime.Now.ToString("HH:mm:ss"),
                changes = changesList,
                symbolRatings = symbolRatings
            }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "RunPortfolioScanAsync failed.");
        }
    }

    /// <summary>API: İşlem yap (al/sat).</summary>
    [HttpPost]
    public async Task<IActionResult> ExecuteTrade([FromBody] TradeRequest request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            if (!ValidateTradeRequest(request, out string? validationError))
                return Json(new { success = false, error = validationError ?? "Invalid request.", timestamp });

            var userId = request!.UserId ?? "demo_user";
            if (!EnforceExecutionGuardrails(userId, out string? guardError))
                return Json(new { success = false, error = guardError ?? "Execution not allowed.", timestamp });

            SafeLog(LogLevel.Information, "Manual ExecuteTrade: {UserId} {Side} {Symbol} qty={Qty}", userId, request.Side, request.Symbol, request.Quantity);
            
            var order = await _orderExecutor.ExecuteMarketOrderAsync(
                userId,
                request.Symbol!,
                request.Side,
                request.Quantity
            ).ConfigureAwait(false);

            return Json(new
            {
                success = order.Status == OrderStatus.FILLED,
                message = order.Status == OrderStatus.FILLED ? "OK" : (order.ErrorMessage ?? "Order not filled"),
                timestamp = timestamp,
                order = new
                {
                    id = order.Id,
                    symbol = order.Symbol,
                    side = order.Side.ToString(),
                    quantity = order.Quantity,
                    executedPrice = order.ExecutedPrice,
                    commission = order.Commission,
                    slippage = order.Slippage,
                    status = order.Status.ToString()
                },
                error = order.ErrorMessage
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "ExecuteTrade failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    /// <summary>API: Otonom İşlem (Kademeli Giriş). Miktar analizden (RecommendedQuantity) hesaplandığı için request.Quantity zorunlu değildir.</summary>
    [HttpPost]
    public async Task<IActionResult> AutoTrade([FromBody] TradeRequest request)
    {
        var timestamp = DateTime.UtcNow;
        try
        {
            if (request == null)
                return Json(new { success = false, error = "Request body required.", timestamp });
            if (!ValidateSymbol(request.Symbol, out string? symbolError))
                return Json(new { success = false, error = symbolError ?? "Invalid symbol.", timestamp });

            var userId = request!.UserId ?? "demo_user";
            if (!EnforceExecutionGuardrails(userId, out string? guardError))
                return Json(new { success = false, error = guardError ?? "Execution not allowed.", timestamp });

            CoinAnalysis? analysis;
            if (string.Equals(request.Symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase))
            {
                analysis = BuildTestCoinAnalysis();
                if (analysis == null)
                    return Json(new { success = false, error = "Test coin analizi oluşturulamadı.", timestamp });
            }
            else if (request.Snapshot != null && request.Snapshot.CurrentPrice > 0 && request.Snapshot.RecommendedQuantity > 0)
            {
                analysis = BuildAnalysisFromSnapshot(request.Symbol!, request.Snapshot);
            }
            else
            {
                analysis = _marketCache.GetTopAiCoins().FirstOrDefault(c => string.Equals(c.Symbol, request.Symbol, StringComparison.OrdinalIgnoreCase));
                if (analysis == null)
                {
                    if (request.AllowLiveAnalysis)
                    {
                        analysis = await BuildLiveAnalysisForSymbolAsync(request.Symbol!).ConfigureAwait(false);
                        if (analysis == null)
                            return Json(new { success = false, error = "Fiyat alınamadı veya sembol geçersiz.", timestamp });
                    }
                    else
                        return Json(new { success = false, error = "Sinyal artık geçerli değil. (Quantum Execute yalnızca sayfa sinyali sağlandığında çalışır.)", timestamp });
                }
            }

            SafeLog(LogLevel.Information, "AutoTrade (Ladder): {UserId} {Symbol}", userId, request.Symbol);

            var order = await _orderExecutor.ExecuteLadderedOrderAsync(userId, analysis).ConfigureAwait(false);

            if (order == null)
                return Json(new { success = false, error = "Kademeli emir başlatılamadı.", timestamp });
            if (order.Status != OrderStatus.FILLED)
                return Json(new { success = false, error = order.ErrorMessage ?? "Kademeli emir başlatılamadı.", timestamp });

            return Json(new
            {
                success = true,
                message = "Kademeli emirler (Ladder) başarıyla iletildi.",
                timestamp = timestamp,
                rationaleSummary = analysis.Rationale
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "AutoTrade failed.");
            return Json(new { success = false, error = ex.Message, timestamp });
        }
    }

    #endregion

    #region Validation & guardrails (private)

    private static bool ValidateSymbol(string? symbol, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(symbol)) { error = "Symbol is required."; return false; }
        if (symbol.Length > 20) { error = "Symbol too long."; return false; }
        return true;
    }

    private static bool ValidateTradeRequest(TradeRequest? request, out string? error)
    {
        error = null;
        if (request == null) { error = "Request body required."; return false; }
        if (!ValidateSymbol(request.Symbol, out error)) return false;
        if (request.Quantity <= 0 && !string.Equals(request.Symbol, TestCoinService.TestSymbol, StringComparison.OrdinalIgnoreCase)) { error = "Quantity must be positive."; return false; }
        return true;
    }

    /// <summary>Docs (SCANNER_PORTFOLIO_ALIM_KURALLARI) kriterlerine uygun sentetik analiz: AA, PassesFilters, SL/TP.</summary>
    private CoinAnalysis? BuildTestCoinAnalysis()
    {
        decimal price = _testCoinService.GetPrice();
        if (price <= 0) return null;
        decimal atr = price * TradingBotConstants.LadderFillAtrFallbackPercent;
        decimal sl = price - (TradingBotConstants.K1Min * atr);
        decimal tp = price + (TradingBotConstants.K2Normal * atr);
        if (sl <= 0) sl = price * 0.98m;
        decimal riskPerUnit = price - sl;
        decimal recommendedQty = riskPerUnit > 0 ? TradingBotConstants.RiskPerTradeUsdt / riskPerUnit : TradingBotConstants.MaxPositionSizeUsdt / price;
        recommendedQty = Math.Min(recommendedQty, TradingBotConstants.MaxPositionSizeUsdt / price);
        recommendedQty = Math.Round(recommendedQty, TradingBotConstants.QuantityDecimalPlaces);
        if (recommendedQty <= 0) recommendedQty = Math.Round(100m / price, TradingBotConstants.QuantityDecimalPlaces);

        var stage2 = Math.Round(price * TradingBotConstants.LadderStage2FallbackPercent, TradingBotConstants.PriceDecimalPlaces);
        var stage3 = Math.Round(price * TradingBotConstants.LadderStage3FallbackPercent, TradingBotConstants.PriceDecimalPlaces);

        return new CoinAnalysis
        {
            Symbol = TestCoinService.TestSymbol,
            CurrentPrice = price,
            Change24h = 0,
            Volume24h = 1_000_000m,
            Score = 78m,
            InstitutionalRating = "AA",
            R2 = 0.68m,
            ExpectedValue = 0.0025m,
            KellyFraction = 0.38m,
            StopLoss = Math.Round(sl, TradingBotConstants.PriceDecimalPlaces),
            TakeProfit = Math.Round(tp, TradingBotConstants.PriceDecimalPlaces),
            PassesFilters = true,
            IsTradeable = true,
            RecommendedQuantity = recommendedQty,
            ATR = atr,
            Score1h = 70m,
            Score4h = 72m,
            RegressionSlope = 0.001m,
            ZScore = 0.5m,
            IsAboveCloud = true,
            IsAboveCloud4h = true,
            ADX = 22m,
            RegimeType = "Trend",
            HasBOS = false,
            HasCHoCH = false,
            HasFVG = true,
            HasOrderBlock = true,
            RiskScore = 0m,
            VolatilityScore = 28m,
            LiquidityScore = 100m,
            TrendStrengthScore = 19m,
            Rationale = "Test coin (sanal): BTC bazlı simülasyon. Docs kriterlerine uygun AA sinyali. Al/sat kar testi.",
            RationaleSummary = "Test coin — BTC grafik/hacim bazlı hareket, kademeli alım tetikleme testi",
            LadderStagePrices = new List<decimal> { stage2, stage3 },
            SuggestedEntryType = "Market",
            ExecutionType = "MARKET",
            DetectedPatterns = new List<string> { "TestCoin" },
            AnalyzedAt = DateTime.UtcNow
        };
    }

    /// <summary>Scanner "Al" butonu: Sayfadaki mevcut analizi kullanır; cache/canlı analiz atlanır, anında emir.</summary>
    private static CoinAnalysis BuildAnalysisFromSnapshot(string symbol, TradeRequestSnapshot snapshot)
    {
        decimal price = snapshot.CurrentPrice;
        decimal atr = snapshot.nATR > 0
            ? (price * (snapshot.nATR.Value / 100m))
            : (price * TradingBotConstants.LadderFillAtrFallbackPercent);
        decimal sl = snapshot.StopLoss > 0 ? snapshot.StopLoss : Math.Round(price - (TradingBotConstants.K1Min * atr), TradingBotConstants.PriceDecimalPlaces);
        decimal tp = snapshot.TakeProfit > 0 ? snapshot.TakeProfit : Math.Round(price + (TradingBotConstants.K2Normal * atr), TradingBotConstants.PriceDecimalPlaces);
        decimal price2 = TradingBotConstants.GetLadderStage2Price(price, atr);
        decimal price3 = TradingBotConstants.GetLadderStage3Price(price, atr);
        price2 = Math.Round(price2, TradingBotConstants.PriceDecimalPlaces);
        price3 = Math.Round(price3, TradingBotConstants.PriceDecimalPlaces);

        return new CoinAnalysis
        {
            Symbol = symbol,
            CurrentPrice = price,
            Change24h = 0,
            Volume24h = 0,
            Score = 70m,
            InstitutionalRating = "A",
            StopLoss = sl,
            TakeProfit = tp,
            PassesFilters = true,
            IsTradeable = true,
            RecommendedQuantity = Math.Round(snapshot.RecommendedQuantity, TradingBotConstants.QuantityDecimalPlaces),
            ATR = atr,
            LadderStagePrices = new List<decimal> { price2, price3 },
            Rationale = "Scanner Al — anlık snapshot ile anında emir",
            RationaleSummary = "Scanner Al (snapshot)",
            ExecutionType = "MARKET",
            DetectedPatterns = new List<string> { "ManualAl" },
            AnalyzedAt = DateTime.UtcNow
        };
    }

    /// <summary>Scanner "Al" butonu: Cache'de yoksa canlı fiyat ile Test coin mantığında analiz üretir; kademeli alım yapılır.</summary>
    private async Task<CoinAnalysis?> BuildLiveAnalysisForSymbolAsync(string symbol)
    {
        decimal price;
        try
        {
            price = await _binanceClient.GetPriceAsync(symbol).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
        if (price <= 0) return null;

        decimal atr = price * TradingBotConstants.LadderFillAtrFallbackPercent;
        decimal sl = price - (TradingBotConstants.K1Min * atr);
        decimal tp = price + (TradingBotConstants.K2Normal * atr);
        if (sl <= 0) sl = price * 0.98m;
        decimal riskPerUnit = price - sl;
        decimal recommendedQty = riskPerUnit > 0 ? TradingBotConstants.RiskPerTradeUsdt / riskPerUnit : TradingBotConstants.MaxPositionSizeUsdt / price;
        recommendedQty = Math.Min(recommendedQty, TradingBotConstants.MaxPositionSizeUsdt / price);
        recommendedQty = Math.Round(recommendedQty, TradingBotConstants.QuantityDecimalPlaces);
        if (recommendedQty <= 0) recommendedQty = Math.Round(100m / price, TradingBotConstants.QuantityDecimalPlaces);

        var stage2 = Math.Round(price * TradingBotConstants.LadderStage2FallbackPercent, TradingBotConstants.PriceDecimalPlaces);
        var stage3 = Math.Round(price * TradingBotConstants.LadderStage3FallbackPercent, TradingBotConstants.PriceDecimalPlaces);

        return new CoinAnalysis
        {
            Symbol = symbol,
            CurrentPrice = price,
            Change24h = 0,
            Volume24h = 0,
            Score = 70m,
            InstitutionalRating = "A",
            R2 = 0.6m,
            ExpectedValue = 0.001m,
            KellyFraction = 0.3m,
            StopLoss = Math.Round(sl, TradingBotConstants.PriceDecimalPlaces),
            TakeProfit = Math.Round(tp, TradingBotConstants.PriceDecimalPlaces),
            PassesFilters = true,
            IsTradeable = true,
            RecommendedQuantity = recommendedQty,
            ATR = atr,
            Score1h = 70m,
            Score4h = 70m,
            RegressionSlope = 0.001m,
            ZScore = 0.5m,
            IsAboveCloud = true,
            IsAboveCloud4h = true,
            ADX = 20m,
            RegimeType = "Trend",
            HasBOS = false,
            HasCHoCH = false,
            HasFVG = true,
            HasOrderBlock = false,
            RiskScore = 0m,
            VolatilityScore = 30m,
            LiquidityScore = 80m,
            TrendStrengthScore = 20m,
            Rationale = "Manuel alım (Scanner Al butonu). Canlı fiyat ile kademeli giriş.",
            RationaleSummary = "Scanner Al — kullanıcı onayı ile bota gönderildi",
            LadderStagePrices = new List<decimal> { stage2, stage3 },
            SuggestedEntryType = "Market",
            ExecutionType = "MARKET",
            DetectedPatterns = new List<string> { "ManualAl" },
            AnalyzedAt = DateTime.UtcNow
        };
    }

    /// <summary>Checks bot enabled, max open positions. Returns false and message if execution not allowed.</summary>
    private bool EnforceExecutionGuardrails(string userId, out string? error)
    {
        error = null;
        var opts = _options.Value;
        if (!opts.Enabled)
        {
            error = "TradingBot is disabled.";
            return false;
        }
        var openPositions = _positionService.GetOpenPositions(userId);
        if (openPositions.Count >= TradingBotConstants.MaxOpenPositions)
        {
            error = "Max open positions reached.";
            return false;
        }
        return true;
    }

    private void SafeLog(LogLevel level, string message, params object?[] args)
    {
        try { _logger.Log(level, message, args); }
        catch { }
    }

    private void SafeLog(LogLevel level, Exception? ex, string message, params object?[] args)
    {
        try
        {
            if (ex != null) _logger.Log(level, ex, message, args);
            else _logger.Log(level, message, args);
        }
        catch { }
    }

    #endregion

    #region Request DTOs (unchanged)

    public class ScanRequest
    {
        public int? TopN { get; set; }
        public decimal? MinScore { get; set; }
    }

    public class ScanSymbolsRequest
    {
        public List<string>? Symbols { get; set; }
        /// <summary>Backtest için: geriye bakış süresi (dakika). 15, 30, 45, 60, 120, 240, 360, 480, 600, 720, 1440.</summary>
        public int? LookbackMinutes { get; set; }
        /// <summary>Canlı tarama için: pencere süresi (dakika). 15, 30, 45, 60, 120, 240, 360, 480, 600, 720, 1440. Varsayılan 30.</summary>
        public int? WindowMinutes { get; set; }
    }

    public class PortfolioScanRequest
    {
        public string? UserId { get; set; }
    }

    public class FuturesTickersRequest
    {
        /// <summary>Boş ise hacme göre ilk 300 türev döner; dolu ise sadece bu semboller (Scanner spot ile eşleşme için).</summary>
        public List<string>? Symbols { get; set; }
    }

    public class CreateWalletRequest
    {
        public string? UserId { get; set; }
        public decimal? InitialBalance { get; set; }
    }

    public class TradeRequest
    {
        public string? UserId { get; set; }
        public string? Symbol { get; set; }
        public OrderSide Side { get; set; }
        public decimal Quantity { get; set; }
        /// <summary>true = Al butonu (cache yoksa canlı fiyat ile alım); false = Quantum Execute (yalnızca sinyal/cache geçerliyse).</summary>
        public bool AllowLiveAnalysis { get; set; }
        /// <summary>Scanner'dan gönderilen anlık analiz; varsa cache/canlı analiz atlanır, anında emir atılır.</summary>
        public TradeRequestSnapshot? Snapshot { get; set; }
    }

    public class TradeRequestSnapshot
    {
        public decimal CurrentPrice { get; set; }
        public decimal RecommendedQuantity { get; set; }
        public decimal StopLoss { get; set; }
        public decimal TakeProfit { get; set; }
        public decimal? nATR { get; set; }
    }
}
#endregion