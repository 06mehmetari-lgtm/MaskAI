using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MaskAL.Domain.TradingBot;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Analysis;
using MaskAL.Domain.TradingBot.Services;
using MaskAL.Domain.TradingBot.Models;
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
    private readonly MarketCache _marketCache;
    private readonly TestCoinService _testCoinService;
    private readonly IOptions<TradingBotOptions> _options;
    private readonly ILogger<TradingBotController> _logger;

    public TradingBotController(
        IBinanceRestClient binanceClient,
        MarketScanner marketScanner,
        WalletService walletService,
        PositionService positionService,
        OrderExecutor orderExecutor,
        TradeHistoryService tradeHistory,
        MarketCache marketCache,
        TestCoinService testCoinService,
        IOptions<TradingBotOptions> options,
        ILogger<TradingBotController> logger)
    {
        _binanceClient = binanceClient;
        _marketScanner = marketScanner;
        _walletService = walletService;
        _positionService = positionService;
        _orderExecutor = orderExecutor;
        _tradeHistory = tradeHistory;
        _marketCache = marketCache;
        _testCoinService = testCoinService;
        _options = options;
        _logger = logger;
    }

    #region Pages (Views)

    /// <summary>Test sayfası - Gerçek Binance verilerini göster.</summary>
    public IActionResult Test() => View();

    /// <summary>Test Sayfamız - Sanal test coin (TESTUSDT) ve alım tetikleyici.</summary>
    public IActionResult TestCoin() => View();

    /// <summary>Scanner sayfası - En iyi coinleri bul.</summary>
    public IActionResult Scanner() => View();

    /// <summary>Portfolio sayfası - Paper trading.</summary>
    public IActionResult Portfolio() => View();

    /// <summary>LivePrices view.</summary>
    public IActionResult LivePrices() => View();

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
            }).ConfigureAwait(false);
            }

            var positions = _positionService.GetOpenPositions(userId);
            var recentTrades = _tradeHistory.GetRecentTrades(userId, 20);
            var stats = _tradeHistory.GetStats(userId);

            var positionValue = _positionService.GetTotalPositionValue(userId);
            _walletService.UpdateTotalValue(userId, positionValue);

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
                    lastTrailingUpdateAt = p.LastTrailingUpdateAt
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
                }
            });
        }
        catch (Exception ex)
        {
            SafeLog(LogLevel.Error, ex, "GetPortfolio failed for {UserId}", userId);
            return Json(new { success = false, error = ex.Message, timestamp = timestamp });
        }
    }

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
    }
}
#endregion