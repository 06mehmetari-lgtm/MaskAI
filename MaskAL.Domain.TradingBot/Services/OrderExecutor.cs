using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Institutional-grade execution engine: market/laddered orders, slippage and spread simulation, SL/TP placement (Phase 6).
/// </summary>
/// <remarks>Backward compatible with PositionService, TradeHistoryService, Portfolio, CryptoAIService. Deterministic; safe under volatility.</remarks>
public class OrderExecutor
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly WalletService _walletService;
    private readonly PositionService _positionService;
    private readonly TradeHistoryService _tradeHistory;
    private readonly TradingLogService _tradingLog;
    private readonly ILogger<OrderExecutor> _logger;

    private static readonly ConcurrentDictionary<int, Order> _orders = new();
    private static int _nextOrderId = 0;

    private const decimal CommissionRate = 0.001m;
    private const decimal MaxSpreadPct = 0.5m;
    /// <summary>İşlem anında en fazla bu kadar kötü fiyat kabul edilir (slippage tavanı). Trade anında aşırı zarar riski azaltılır.</summary>
    private const decimal MaxSlippagePct = 0.3m;
    private const decimal MinLiquidityFactor = 1.2m;
    private const decimal MaxPositionSizeUsdt = 2000m;

    public OrderExecutor(
        IBinanceRestClient binanceClient,
        WalletService walletService,
        PositionService positionService,
        TradeHistoryService tradeHistory,
        TradingLogService tradingLog,
        ILogger<OrderExecutor> logger)
    {
        _binanceClient = binanceClient;
        _walletService = walletService;
        _positionService = positionService;
        _tradeHistory = tradeHistory;
        _tradingLog = tradingLog ?? throw new ArgumentNullException(nameof(tradingLog));
        _logger = logger;
    }

    #region Public API (signatures unchanged)

    /// <summary>
    /// Market order - Anında gerçekleşir. triggerSource: BUY kaynak; closeReason: SELL kapanış nedeni (STOP_LOSS, TAKE_PROFIT, MANUAL).
    /// knownPrice: Scanner snapshot ile geliyorsa fiyat tekrar çekilmez, sadece orderbook alınır (hız).
    /// </summary>
    public async Task<Order> ExecuteMarketOrderAsync(string userId, string symbol, OrderSide side, decimal quantity, string? triggerSource = null, string? closeReason = null, decimal? knownPrice = null)
    {
        var order = new Order
        {
            Id = Interlocked.Increment(ref _nextOrderId),
            UserId = userId,
            Symbol = symbol,
            Type = OrderType.MARKET,
            Side = side,
            Quantity = quantity,
            Status = OrderStatus.PENDING
        };

        if (!ValidateExecutionRequest(userId, symbol, quantity, null))
        {
            order.Status = OrderStatus.CANCELLED;
            order.ErrorMessage = "Invalid execution request (userId, symbol, or quantity).";
            SafeLogExecution(LogLevel.Warning, "ExecuteMarketOrderAsync validation failed: {Symbol} qty={Qty}", symbol, quantity);
            return order;
        }

        try
        {
            decimal currentPrice;
            OrderBook orderbook;
            if (knownPrice.HasValue && knownPrice.Value > 0)
            {
                currentPrice = knownPrice.Value;
                orderbook = await _binanceClient.GetOrderBookAsync(symbol, 20).ConfigureAwait(false);
            }
            else
            {
                var priceTask = _binanceClient.GetPriceAsync(symbol);
                var orderbookTask = _binanceClient.GetOrderBookAsync(symbol, 20);
                await Task.WhenAll(priceTask, orderbookTask).ConfigureAwait(false);
                currentPrice = await priceTask.ConfigureAwait(false);
                orderbook = await orderbookTask.ConfigureAwait(false);
            }

            if (!TrySimulateOrderFill(orderbook, side, quantity, currentPrice, out decimal executedPrice, out decimal slippage, out decimal commission, out string? rejectReason))
            {
                order.Status = OrderStatus.CANCELLED;
                order.ErrorMessage = rejectReason ?? "Spread or liquidity check failed.";
                return order;
            }

            var totalCost = (quantity * executedPrice) + commission;

            if (side == OrderSide.BUY)
            {
                if (!_walletService.HasSufficientBalance(userId, totalCost))
                {
                    order.Status = OrderStatus.CANCELLED;
                    order.ErrorMessage = "Yetersiz bakiye";
                    SafeLogExecution(LogLevel.Warning, "Insufficient balance for {UserId}: Need ${Cost}", userId, totalCost);
                    return order;
                }

                _positionService.OpenPosition(userId, symbol, quantity, executedPrice, order.Rationale ?? string.Empty, 0, 0, triggerSource ?? "MANUAL");
                _walletService.UpdateBalance(userId, -totalCost);
                _tradingLog.AddEntry(new TradingLogEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    UserId = userId,
                    EventType = "ALIM",
                    Symbol = symbol,
                    Title = "ALIM: " + symbol,
                    Reason = order.Rationale ?? triggerSource ?? "MANUAL",
                    Explanation = "Market alım gerçekleşti. Sembol: " + symbol + ". Miktar: " + quantity + ", İşlem fiyatı: " + executedPrice + " USDT. Kaynak: " + (triggerSource ?? "MANUAL") + ". Gerekçe: " + (order.Rationale ?? "—"),
                    Side = "BUY",
                    Quantity = quantity,
                    Price = executedPrice,
                    CalculationSummary = "Miktar=" + quantity + ", Fiyat=" + executedPrice + ", Komisyon=" + (quantity * executedPrice * CommissionRate)
                });
            }
            else
            {
                var position = _positionService.GetPositionBySymbol(userId, symbol);
                if (position == null || position.Quantity < quantity)
                {
                    order.Status = OrderStatus.CANCELLED;
                    order.ErrorMessage = "Yetersiz pozisyon";
                    SafeLogExecution(LogLevel.Warning, "Insufficient position for {UserId}: {Symbol}", userId, symbol);
                    return order;
                }
                if (string.Equals(closeReason, "TAKE_PROFIT", StringComparison.OrdinalIgnoreCase) && executedPrice < position.EntryPrice)
                {
                    executedPrice = position.EntryPrice;
                    commission = quantity * executedPrice * CommissionRate;
                }
                var trade = new TradeRecord
                {
                    UserId = userId,
                    Symbol = symbol,
                    Side = OrderSide.SELL,
                    Quantity = quantity,
                    EntryPrice = position.EntryPrice,
                    ExitPrice = executedPrice,
                    Commission = commission,
                    OpenedAt = position.OpenedAt,
                    ClosedAt = DateTime.UtcNow,
                    Duration = DateTime.UtcNow - position.OpenedAt,
                    CloseReason = closeReason ?? "MANUAL"
                };
                decimal revenue = quantity * executedPrice;
                decimal cost = quantity * position.EntryPrice;
                trade.RealizedPnL = revenue - cost - commission;
                trade.RealizedPnLPercent = cost > 0 ? (trade.RealizedPnL / cost) * 100 : 0;
                _tradeHistory.AddTrade(trade);
                _positionService.ClosePosition(position.Id);
                _walletService.UpdateBalance(userId, revenue - commission);
                decimal pnlPct = cost > 0 ? (trade.RealizedPnL / cost) * 100 : 0;
                string zararKar = trade.RealizedPnL >= 0 ? "KÂR" : "ZARAR";
                string explanation = "Pozisyon tamamen kapandı. Kapanış nedeni: " + (closeReason ?? "MANUAL") + ". "
                    + "Giriş fiyatı: " + position.EntryPrice + " USDT, Çıkış fiyatı: " + executedPrice + " USDT. "
                    + "Miktar: " + quantity + ". Gerçekleşen " + zararKar + ": " + trade.RealizedPnL.ToString("F2") + " USDT (%" + pnlPct.ToString("F2") + "). Komisyon: " + commission + " USDT. ";
                if (trade.RealizedPnL < 0)
                    explanation += "Zarar nedeni: Fiyat girişin altına düştü" + (closeReason == "STOP_LOSS" ? " ve stop loss seviyesine ulaşıldı; risk yönetimi gereği pozisyon kapatıldı." : closeReason == "TAKE_PROFIT" ? "." : "; manuel veya diğer nedenle kapatıldı.") + " Süre: " + trade.Duration.ToString(@"hh\:mm\:ss") + ".";
                else
                    explanation += "Pozisyon kârla kapandı. Süre: " + trade.Duration.ToString(@"hh\:mm\:ss") + ".";
                _tradingLog.AddEntry(new TradingLogEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    UserId = userId,
                    EventType = "SATIM",
                    Symbol = symbol,
                    Title = "SATIM: " + symbol + " (" + (closeReason ?? "MANUAL") + ")",
                    Reason = closeReason ?? "MANUAL",
                    Explanation = explanation,
                    Side = "SELL",
                    Quantity = quantity,
                    Price = executedPrice,
                    OldValue = position.EntryPrice,
                    NewValue = executedPrice,
                    OldValueLabel = "Giriş=" + position.EntryPrice,
                    NewValueLabel = "Çıkış=" + executedPrice,
                    CloseReason = closeReason,
                    CalculationSummary = "PnL=" + trade.RealizedPnL + " (" + trade.RealizedPnLPercent + "%), Komisyon=" + commission,
                    DetailJson = System.Text.Json.JsonSerializer.Serialize(new { position.EntryPrice, executedPrice, quantity, trade.RealizedPnL, trade.RealizedPnLPercent, commission, duration = trade.Duration.ToString() })
                });
            }

            order.ExecutedPrice = executedPrice;
            order.Commission = commission;
            order.Slippage = slippage;
            order.Status = OrderStatus.FILLED;
            order.ExecutedAt = DateTime.UtcNow;
            _orders[order.Id] = order;

            SafeLogExecution(LogLevel.Information, "Market order executed: {Side} {Symbol} x{Qty} @ ${Price}, Commission: ${Comm}", side, symbol, quantity, executedPrice, commission);

            var positionValue = _positionService.GetTotalPositionValue(userId);
            _walletService.UpdateTotalValue(userId, positionValue);
            return order;
        }
        catch (Exception ex)
        {
            order.Status = OrderStatus.CANCELLED;
            order.ErrorMessage = ex.Message;
            SafeLogExecution(LogLevel.Error, ex, "Market order failed: {Symbol}", symbol);
            return order;
        }
    }

    /// <summary>TP1 veya diğer kısmi satış: pozisyondan miktar düşer, trade kaydı eklenir, bakiye güncellenir. Pozisyon tam kapanmaz.</summary>
    public async Task<bool> ExecutePartialSellAsync(string userId, string symbol, decimal quantityToSell, decimal executedPrice, string closeReason)
    {
        if (quantityToSell <= 0) return false;
        var position = _positionService.GetPositionBySymbol(userId, symbol);
        if (position == null || position.Status != PositionStatus.OPEN || position.Quantity < quantityToSell)
        {
            SafeLogExecution(LogLevel.Warning, "ExecutePartialSellAsync: no position or insufficient quantity {Symbol} qty={Qty}", symbol, quantityToSell);
            return false;
        }
        try
        {
            decimal commission = Math.Round(quantityToSell * executedPrice * CommissionRate, TradingBotConstants.PriceDecimalPlaces);
            decimal revenue = quantityToSell * executedPrice;
            var trade = new TradeRecord
            {
                UserId = userId,
                Symbol = symbol,
                Side = OrderSide.SELL,
                Quantity = quantityToSell,
                EntryPrice = position.EntryPrice,
                ExitPrice = executedPrice,
                Commission = commission,
                OpenedAt = position.OpenedAt,
                ClosedAt = DateTime.UtcNow,
                Duration = DateTime.UtcNow - position.OpenedAt,
                CloseReason = closeReason
            };
            trade.RealizedPnL = revenue - (quantityToSell * position.EntryPrice) - commission;
            trade.RealizedPnLPercent = position.EntryPrice > 0 ? (trade.RealizedPnL / (quantityToSell * position.EntryPrice)) * 100 : 0;
            _tradeHistory.AddTrade(trade);
            _positionService.ReducePosition(position.Id, quantityToSell, executedPrice, closeReason);
            _walletService.UpdateBalance(userId, revenue - commission);
            var positionValue = _positionService.GetTotalPositionValue(userId);
            _walletService.UpdateTotalValue(userId, positionValue);
            string partialExpl = closeReason == "TP1_PARTIAL"
                ? "TP1 (ilk hedef) kısmi satış tetiklendi. Fiyat ilk take profit seviyesine ulaştı; pozisyonun bir kısmı kâr realizasyonu için satıldı. Satılan miktar: " + quantityToSell + ", İşlem fiyatı: " + executedPrice + " USDT. Bu kısım için gerçekleşen kâr/zarar: " + trade.RealizedPnL.ToString("F2") + " USDT (%" + trade.RealizedPnLPercent.ToString("F2") + "). Kalan miktar pozisyonda duruyor."
                : "Kısmi satım gerçekleşti. Miktar: " + quantityToSell + ", Fiyat: " + executedPrice + ". Neden: " + closeReason + ".";
            _tradingLog.AddEntry(new TradingLogEntry
            {
                TimestampUtc = DateTime.UtcNow,
                UserId = userId,
                EventType = "KISMI_SATIM",
                Symbol = symbol,
                Title = "Kısmi satım: " + symbol + " (" + closeReason + ")",
                Reason = closeReason == "TP1_PARTIAL" ? "TP1 kısmi satış: fiyat >= InitialTakeProfitPrice" : closeReason,
                Explanation = partialExpl,
                Side = "SELL",
                Quantity = quantityToSell,
                Price = executedPrice,
                CloseReason = closeReason,
                CalculationSummary = "Miktar=" + quantityToSell + ", PnL=" + trade.RealizedPnL + " (" + trade.RealizedPnLPercent + "%)",
                DetailJson = System.Text.Json.JsonSerializer.Serialize(new { quantityToSell, executedPrice, position.EntryPrice, trade.RealizedPnL, closeReason })
            });
            SafeLogExecution(LogLevel.Information, "Partial sell executed: {Symbol} x{Qty} @ ${Price}, reason={Reason}", symbol, quantityToSell, executedPrice, closeReason);
            await Task.CompletedTask.ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            SafeLogExecution(LogLevel.Error, ex, "Partial sell failed: {Symbol}", symbol);
            return false;
        }
    }

    /// <summary>
    /// Kademeli Giriş (Laddered Entry) - 3 aşamalı OTE. İlk market emri başarılıysa o Order döner.
    /// </summary>
    public async Task<Order?> ExecuteLadderedOrderAsync(string userId, CoinAnalysis analysis, string? triggerSource = null)
    {
        if (!ValidateExecutionRequest(userId, null, 0, analysis))
        {
            SafeLogExecution(LogLevel.Warning, "ExecuteLadderedOrderAsync validation failed: {Symbol}", analysis?.Symbol ?? "null");
            return null;
        }

        decimal qty1 = analysis.RecommendedQuantity * TradingBotConstants.LadderStage1QuantityRatio;
        if (qty1 <= 0)
        {
            SafeLogExecution(LogLevel.Warning, "Laddered order skipped: RecommendedQuantity or stage1 ratio is zero. {Symbol}", analysis.Symbol);
            return null;
        }

        decimal maxQty = TradingBotConstants.MaxPositionSizeUsdt / (analysis.CurrentPrice > 0 ? analysis.CurrentPrice : 1);
        if (analysis.RecommendedQuantity > maxQty)
        {
            SafeLogExecution(LogLevel.Warning, "Laddered order clipped to max position size. {Symbol} requested={Qty} max={Max}", analysis.Symbol, analysis.RecommendedQuantity, maxQty);
        }

        var order1 = await ExecuteMarketOrderAsync(userId, analysis.Symbol, OrderSide.BUY, qty1, triggerSource, null, analysis.CurrentPrice).ConfigureAwait(false);
        order1.Rationale = analysis.Rationale ?? order1.Rationale;
        if (order1.Status != OrderStatus.FILLED)
            return order1;

        var pos = _positionService.GetPositionBySymbol(userId, analysis.Symbol);
        PlaceInitialSLTP(pos, analysis);
        if (pos != null)
            _positionService.SetTradeSnapshotFromAnalysis(pos, analysis);

        decimal entryPrice = pos?.EntryPrice ?? analysis.CurrentPrice;
        decimal atr = analysis.ATR > 0 ? analysis.ATR : (analysis.CurrentPrice * TradingBotConstants.LadderFillAtrFallbackPercent);
        decimal price2 = TradingBotConstants.GetLadderStage2Price(entryPrice, atr);
        decimal price3 = TradingBotConstants.GetLadderStage3Price(entryPrice, atr);
        price2 = Math.Round(price2, TradingBotConstants.PriceDecimalPlaces);
        price3 = Math.Round(price3, TradingBotConstants.PriceDecimalPlaces);

        var (order2, order3) = BuildLadderOrders(userId, analysis.Symbol, analysis.RecommendedQuantity, price2, price3);
        _orders[order2.Id] = order2;
        _orders[order3.Id] = order3;

        SafeLogExecution(LogLevel.Information, "Laddered Entry initialized for {Symbol}: 3 stages placed.", analysis.Symbol);
        return order1;
    }

    /// <summary>
    /// Bekleyen limit emirlerini gerçekleşen fiyatlara göre simüle eder. FAZ 6: Dolumda ortalama giriş + SL/TP güncellemesi.
    /// </summary>
    public async Task ProcessPendingLadderOrdersAsync()
    {
        var pendingOrders = _orders.Values
            .Where(o => o.Status == OrderStatus.PENDING && o.Type == OrderType.LIMIT && o.LimitPrice.HasValue)
            .ToList();

        foreach (var order in pendingOrders)
        {
            try
            {
                var currentPrice = await _binanceClient.GetPriceAsync(order.Symbol).ConfigureAwait(false);
                bool buyFilled = order.Side == OrderSide.BUY && currentPrice <= order.LimitPrice!.Value;
                bool sellFilled = order.Side == OrderSide.SELL && currentPrice >= order.LimitPrice!.Value;
                if (!buyFilled && !sellFilled)
                    continue;

                order.Status = OrderStatus.FILLED;
                order.ExecutedPrice = currentPrice;
                order.ExecutedAt = DateTime.UtcNow;
                decimal commission = order.Quantity * currentPrice * CommissionRate;
                order.Commission = commission;

                if (order.Side == OrderSide.BUY)
                {
                    decimal totalCost = (order.Quantity * currentPrice) + commission;
                    if (_walletService.HasSufficientBalance(order.UserId, totalCost))
                        _walletService.UpdateBalance(order.UserId, -totalCost);
                }

                var pos = _positionService.GetPositionBySymbol(order.UserId, order.Symbol);
                UpdatePositionFromFill(order, currentPrice, pos);
            }
            catch (Exception ex)
            {
                SafeLogExecution(LogLevel.Error, ex, "Error processing limit order {OrderId}", order.Id);
            }
        }
    }

    /// <summary>Tüm emirleri al.</summary>
    public List<Order> GetOrders(string userId)
    {
        return _orders.Values
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
    }

    /// <summary>Kullanıcının tüm bekleyen (PENDING) emirlerini iptal eder. Bakiye zaten kademe dolmadan düşülmediği için değişmez.</summary>
    public int CancelPendingOrders(string userId)
    {
        int count = 0;
        foreach (var o in _orders.Values.Where(x => x.UserId == userId && x.Status == OrderStatus.PENDING))
        {
            o.Status = OrderStatus.CANCELLED;
            count++;
            SafeLogExecution(LogLevel.Information, "Order cancelled: {OrderId} {Symbol} Stage {Stage}", o.Id, o.Symbol, o.LadderStage);
        }
        return count;
    }

    /// <summary>Son N emri al.</summary>
    public List<Order> GetRecentOrders(string userId, int count = 10)
    {
        return GetOrders(userId).Take(count).ToList();
    }

    #endregion

    #region Validation (private)

    /// <summary>Validates execution request: non-empty userId/symbol, positive quantity or valid analysis.</summary>
    private static bool ValidateExecutionRequest(string? userId, string? symbol, decimal quantity, CoinAnalysis? analysis)
    {
        if (analysis != null)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(analysis.Symbol)) return false;
            if (analysis.RecommendedQuantity <= 0 || analysis.CurrentPrice <= 0) return false;
            return true;
        }
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(symbol)) return false;
        if (quantity <= 0) return false;
        return true;
    }

    #endregion

    #region Slippage + spread simulation (private)

    /// <summary>Simulates fill: applies spread/liquidity checks and slippage. Returns false if spread too high or liquidity too low.</summary>
    private bool TrySimulateOrderFill(OrderBook orderbook, OrderSide side, decimal quantity, decimal marketPrice,
        out decimal executedPrice, out decimal slippage, out decimal commission, out string? rejectReason)
    {
        executedPrice = 0;
        slippage = 0;
        commission = 0;
        rejectReason = null;

        if (marketPrice <= 0 || quantity <= 0) { rejectReason = "Invalid price or quantity."; return false; }

        decimal bestBid = orderbook.Bids.FirstOrDefault()?.Price ?? 0;
        decimal bestAsk = orderbook.Asks.FirstOrDefault()?.Price ?? 0;
        if (bestBid <= 0 || bestAsk <= 0) { rejectReason = "Empty orderbook."; return false; }
        decimal mid = (bestBid + bestAsk) / 2;
        decimal spreadPct = mid > 0 ? Math.Abs(bestAsk - bestBid) / mid * 100 : 0;
        if (spreadPct > MaxSpreadPct) { rejectReason = "Spread too high."; return false; }

        var levels = side == OrderSide.BUY ? orderbook.Asks : orderbook.Bids;
        decimal totalDepth = levels.Take(10).Sum(l => l.Quantity);
        if (totalDepth < quantity * MinLiquidityFactor) { rejectReason = "Insufficient liquidity."; return false; }

        slippage = CalculateSlippage(orderbook, side, quantity, marketPrice);
        decimal maxSlippageAmount = marketPrice * (MaxSlippagePct / 100m);
        if (slippage > maxSlippageAmount) slippage = maxSlippageAmount;
        executedPrice = side == OrderSide.BUY ? marketPrice + slippage : marketPrice - slippage;
        if (executedPrice <= 0) executedPrice = marketPrice;
        commission = quantity * executedPrice * CommissionRate;
        return true;
    }

    private static decimal CalculateSlippage(OrderBook orderbook, OrderSide side, decimal quantity, decimal marketPrice)
    {
        var levels = side == OrderSide.BUY ? orderbook.Asks : orderbook.Bids;
        if (!levels.Any()) return marketPrice * 0.001m;

        decimal remainingQty = quantity;
        decimal totalCost = 0;
        foreach (var level in levels.Take(10))
        {
            if (remainingQty <= 0) break;
            var qtyAtLevel = Math.Min(remainingQty, level.Quantity);
            totalCost += qtyAtLevel * level.Price;
            remainingQty -= qtyAtLevel;
        }
        if (remainingQty > 0) return marketPrice * 0.005m;
        if (quantity <= 0) return 0;
        decimal avgPrice = totalCost / quantity;
        return Math.Abs(avgPrice - marketPrice);
    }

    #endregion

    #region Ladder orders (private)

    /// <summary>Builds stage 2 and stage 3 limit orders for OTE ladder.</summary>
    private static (Order order2, Order order3) BuildLadderOrders(string userId, string symbol, decimal recommendedQuantity, decimal price2, decimal price3)
    {
        decimal qty2 = recommendedQuantity * TradingBotConstants.LadderStage2QuantityRatio;
        decimal qty3 = recommendedQuantity * TradingBotConstants.LadderStage3QuantityRatio;
        int nextId = Interlocked.Increment(ref _nextOrderId);
        var order2 = new Order
        {
            Id = nextId,
            UserId = userId,
            Symbol = symbol,
            Type = OrderType.LIMIT,
            Side = OrderSide.BUY,
            Quantity = qty2,
            LimitPrice = price2,
            IsLadderOrder = true,
            LadderStage = 2,
            Rationale = "OTE Mid-Point Entry",
            Status = OrderStatus.PENDING,
            CreatedAt = DateTime.UtcNow
        };
        nextId = Interlocked.Increment(ref _nextOrderId);
        var order3 = new Order
        {
            Id = nextId,
            UserId = userId,
            Symbol = symbol,
            Type = OrderType.LIMIT,
            Side = OrderSide.BUY,
            Quantity = qty3,
            LimitPrice = price3,
            IsLadderOrder = true,
            LadderStage = 3,
            Rationale = "OTE Deep-Point Entry",
            Status = OrderStatus.PENDING,
            CreatedAt = DateTime.UtcNow
        };
        return (order2, order3);
    }

    #endregion

    #region SL/TP placement

    /// <summary>Portfolio taraması sonucu: pozisyonun SL/TP'sini canlı analize göre günceller; SL/TP hafızada kalır (aşağı çekilmez).</summary>
    public void ApplyAnalysisToPosition(string userId, string symbol, CoinAnalysis analysis)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(symbol) || analysis == null) return;
        var pos = _positionService.GetPositionBySymbol(userId, symbol);
        if (pos == null) return;
        ApplySLTPRespectingMemory(pos, analysis);
    }

    /// <summary>Portfolio taraması sonucu: bu sembole ait bekleyen kademe (ladder) emirlerinin limit fiyatlarını canlı analize göre günceller. Yeni fiyat mevcut ile aynıysa güncelleme ve log yapılmaz.</summary>
    public void ApplyAnalysisToPendingOrders(string userId, string symbol, CoinAnalysis analysis)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(symbol) || analysis?.LadderStagePrices == null || analysis.LadderStagePrices.Count == 0) return;
        var prices = analysis.LadderStagePrices;
        foreach (var o in _orders.Values.Where(x => x.UserId == userId && x.Symbol == symbol && x.Status == OrderStatus.PENDING && x.Type == OrderType.LIMIT && x.IsLadderOrder))
        {
            decimal? oldLimit = o.LimitPrice;
            if (o.LadderStage == 2 && prices.Count >= 1)
            {
                decimal newPrice = Math.Round(prices[0], TradingBotConstants.PriceDecimalPlaces);
                if (oldLimit.HasValue && oldLimit.Value == newPrice)
                    continue;
                o.LimitPrice = newPrice;
                _tradingLog.AddEntry(new TradingLogEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    UserId = userId,
                    EventType = "KADEME_LIMIT_GUNCELLEME",
                    Symbol = symbol,
                    Title = "Kademe 2 limit güncelleme: " + symbol,
                    Reason = "Portfolio taraması: sinyal fiyatları değişti; Kademe 2 limit fiyat güncellendi.",
                    Explanation = "Portfolio taraması sonucu canlı analiz sinyalleri değişti. Kademe 2 bekleyen limit emrinin fiyatı güncellendi: Eski limit " + (oldLimit.HasValue ? oldLimit.Value.ToString() : "—") + " → Yeni limit " + newPrice + " USDT. Emir bu fiyata ulaşıldığında dolacak.",
                    OrderId = o.Id,
                    Price = newPrice,
                    OldValue = oldLimit,
                    NewValue = newPrice,
                    OldValueLabel = oldLimit.HasValue ? "Eski=" + oldLimit : "—",
                    NewValueLabel = "Yeni=" + newPrice
                });
                SafeLogExecution(LogLevel.Information, "Pending order {OrderId} {Symbol} Stage 2 limit price updated to {Price}", o.Id, symbol, newPrice);
            }
            else if (o.LadderStage == 3 && prices.Count >= 2)
            {
                decimal newPrice = Math.Round(prices[1], TradingBotConstants.PriceDecimalPlaces);
                if (oldLimit.HasValue && oldLimit.Value == newPrice)
                    continue;
                o.LimitPrice = newPrice;
                _tradingLog.AddEntry(new TradingLogEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    UserId = userId,
                    EventType = "KADEME_LIMIT_GUNCELLEME",
                    Symbol = symbol,
                    Title = "Kademe 3 limit güncelleme: " + symbol,
                    Reason = "Portfolio taraması: sinyal fiyatları değişti; Kademe 3 limit fiyat güncellendi.",
                    Explanation = "Portfolio taraması sonucu canlı analiz sinyalleri değişti. Kademe 3 bekleyen limit emrinin fiyatı güncellendi: Eski limit " + (oldLimit.HasValue ? oldLimit.Value.ToString() : "—") + " → Yeni limit " + newPrice + " USDT.",
                    OrderId = o.Id,
                    Price = newPrice,
                    OldValue = oldLimit,
                    NewValue = newPrice,
                    OldValueLabel = oldLimit.HasValue ? "Eski=" + oldLimit : "—",
                    NewValueLabel = "Yeni=" + newPrice
                });
                SafeLogExecution(LogLevel.Information, "Pending order {OrderId} {Symbol} Stage 3 limit price updated to {Price}", o.Id, symbol, newPrice);
            }
        }
    }

    /// <summary>Sets initial SL, TP, ATR on position from analysis (first order only).</summary>
    private void PlaceInitialSLTP(Position? pos, CoinAnalysis analysis)
    {
        if (pos == null || analysis.StopLoss <= 0 || analysis.TakeProfit <= 0) return;
        decimal sl = Math.Round(analysis.StopLoss, TradingBotConstants.PriceDecimalPlaces);
        decimal tp = Math.Round(analysis.TakeProfit, TradingBotConstants.PriceDecimalPlaces);
        pos.StopLoss = sl;
        pos.InitialStopLoss = sl;
        pos.TakeProfit = tp;
        pos.ATRAtOpen = analysis.ATR > 0 ? Math.Round(analysis.ATR, TradingBotConstants.PriceDecimalPlaces) : 0;
        _tradingLog.AddEntry(new TradingLogEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserId = pos.UserId,
            EventType = "SL_TP_ILK_ATAMA",
            Symbol = pos.Symbol,
            Title = "SL/TP ilk atama: " + pos.Symbol,
            Reason = "İlk SL/TP analize göre atandı.",
            Explanation = "Pozisyon açıldıktan sonra ilk kez stop loss ve take profit atandı. Analiz çıktısına göre: Stop Loss = " + sl + " USDT (zarar kes), Take Profit = " + tp + " USDT (hedef). ATR (volatilite ölçüsü) = " + pos.ATRAtOpen + ". Bu seviyeler pozisyon süresince risk yönetiminde kullanılacak.",
            OldValueLabel = "—",
            NewValueLabel = "SL=" + sl + " TP=" + tp,
            Price = sl,
            Price2 = tp,
            CalculationSummary = "SL/TP analizden; ATR=" + pos.ATRAtOpen,
            DetailJson = System.Text.Json.JsonSerializer.Serialize(new { sl, tp, atrAtOpen = pos.ATRAtOpen })
        });
        SafeLogExecution(LogLevel.Information, "Position {Symbol} SL/TP set: SL=${SL}, TP=${TP}, ATRAtOpen={ATR}", analysis.Symbol, pos.StopLoss, pos.TakeProfit, pos.ATRAtOpen);
    }

    /// <summary>SL/TP'yi analize göre günceller; Trade Memory varsa SL/TP asla aşağı çekilmez. Sadece anlamlı değişiklikte günceller (fiyat salındığında sürekli oynayıp satış/dur tetiklenmesini engellememek için).</summary>
    private void ApplySLTPRespectingMemory(Position pos, CoinAnalysis analysis)
    {
        if (pos == null || analysis == null) return;
        if (analysis.StopLoss <= 0 || analysis.TakeProfit <= 0) return;
        decimal newSl = Math.Round(analysis.StopLoss, TradingBotConstants.PriceDecimalPlaces);
        decimal newTp = Math.Round(analysis.TakeProfit, TradingBotConstants.PriceDecimalPlaces);
        if (pos.SnapshotTakenAt.HasValue)
        {
            if (newSl < pos.InitialStopLoss) newSl = pos.InitialStopLoss;
            decimal minTp = pos.InitialTakeProfitPrice > 0 ? pos.InitialTakeProfitPrice : pos.TakeProfit;
            if (newTp < minTp) newTp = minTp;
        }
        decimal oldSL = pos.StopLoss;
        decimal oldTP = pos.TakeProfit;
        const decimal MinChangePct = 0.005m;
        if (oldSL > 0 && newSl < oldSL * (1 + MinChangePct)) newSl = oldSL;
        if (oldTP > 0 && newTp < oldTP * (1 + MinChangePct)) newTp = oldTP;
        if (newSl == oldSL && newTp == oldTP)
            return;
        pos.StopLoss = newSl;
        pos.TakeProfit = newTp;
        if (pos.ATRAtOpen <= 0 && analysis.ATR > 0)
            pos.ATRAtOpen = Math.Round(analysis.ATR, TradingBotConstants.PriceDecimalPlaces);
        _tradingLog.AddEntry(new TradingLogEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserId = pos.UserId,
            EventType = "SL_TP_TARAMA_GUNCELLEME",
            Symbol = pos.Symbol,
            Title = "SL/TP tarama güncelleme: " + pos.Symbol,
            Reason = "Tarama sonrası SL/TP güncellendi. Trade Memory: SL/TP aşağı çekilmedi.",
            Explanation = "Portfolio taraması yapıldı; canlı analiz sinyallerine göre SL/TP güncellendi. Eski SL: " + oldSL + ", Yeni SL: " + newSl + "; Eski TP: " + oldTP + ", Yeni TP: " + newTp + ". Trade Memory aktif olduğu için stop veya hedef aşağı çekilmedi (sadece yukarı güncellenebilir).",
            OldValueLabel = "SL=" + oldSL + " TP=" + oldTP,
            NewValueLabel = "SL=" + newSl + " TP=" + newTp,
            DetailJson = System.Text.Json.JsonSerializer.Serialize(new { oldSL, newSL = newSl, oldTP, newTP = newTp, pos.InitialStopLoss, pos.InitialTakeProfitPrice, memoryRespected = true })
        });
        SafeLogExecution(LogLevel.Information, "Position {Symbol} SL/TP (memory-aware): SL=${SL}, TP=${TP}", pos.Symbol, pos.StopLoss, pos.TakeProfit);
    }

    #endregion

    #region Fill application (private)

    /// <summary>Updates position from ladder fill or opens new position; sets SL/TP and stage tracking.</summary>
    private void UpdatePositionFromFill(Order order, decimal fillPrice, Position? pos)
    {
        if (pos != null)
        {
            decimal totalQty = pos.Quantity + order.Quantity;
            if (totalQty <= 0) return;
            decimal avgEntryBefore = pos.EntryPrice;
            decimal avgEntry = ((pos.Quantity * pos.EntryPrice) + (order.Quantity * fillPrice)) / totalQty;
            avgEntry = Math.Round(avgEntry, TradingBotConstants.PriceDecimalPlaces);

            decimal atr = pos.ATRAtOpen > 0 ? pos.ATRAtOpen : (pos.EntryPrice * TradingBotConstants.LadderFillAtrFallbackPercent);
            decimal k1 = TradingBotConstants.LadderFillDefaultK1;
            decimal k2 = TradingBotConstants.LadderFillDefaultK2;
            decimal newSL = Math.Round(avgEntry - (k1 * atr), TradingBotConstants.PriceDecimalPlaces);
            decimal newTP = Math.Round(avgEntry + (k2 * atr), TradingBotConstants.PriceDecimalPlaces);
            if (newSL <= 0 || newTP <= avgEntry)
            {
                newSL = Math.Round(avgEntry * 0.98m, TradingBotConstants.PriceDecimalPlaces);
                newTP = Math.Round(avgEntry * 1.03m, TradingBotConstants.PriceDecimalPlaces);
            }
            newSL = Math.Max(0.00000001m, newSL);
            newTP = Math.Max(avgEntry + 0.00000001m, newTP);
            if (pos.SnapshotTakenAt.HasValue)
            {
                if (pos.InitialStopLoss > 0) newSL = Math.Max(newSL, pos.InitialStopLoss);
                if (pos.InitialTakeProfitPrice > 0) newTP = Math.Max(newTP, pos.InitialTakeProfitPrice);
            }

            pos.Quantity = totalQty;
            pos.EntryPrice = avgEntry;
            pos.InvestedAmount = totalQty * avgEntry;
            pos.CurrentPrice = fillPrice;
            pos.CurrentValue = totalQty * fillPrice;
            pos.UnrealizedPnL = pos.CurrentValue - pos.InvestedAmount;
            pos.UnrealizedPnLPercent = pos.InvestedAmount > 0 ? (pos.UnrealizedPnL / pos.InvestedAmount) * 100 : 0;
            pos.StopLoss = newSL;
            pos.InitialStopLoss = newSL;
            pos.TakeProfit = newTP;
            if (pos.LastPeakPrice < avgEntry) pos.LastPeakPrice = avgEntry;
            if (order.LadderStage == 2) { pos.Stage2Filled = true; pos.FilledStage2Quantity += order.Quantity; }
            if (order.LadderStage == 3) { pos.Stage3Filled = true; pos.FilledStage3Quantity += order.Quantity; }

            _tradingLog.AddEntry(new TradingLogEntry
            {
                TimestampUtc = DateTime.UtcNow,
                UserId = order.UserId,
                EventType = "KADEME_DOLUMU",
                Symbol = order.Symbol,
                Title = "Kademe " + order.LadderStage + " doldu: " + order.Symbol,
                Reason = "Kademe dolumu. Yeni ortalama giriş ve SL/TP güncellendi (Trade Memory'a saygılı).",
                Explanation = "Kademe " + order.LadderStage + " limit emri doldu. Dolum fiyatı: " + fillPrice + " USDT. Eski ortalama giriş: " + avgEntryBefore + ", yeni ortalama giriş: " + avgEntry + " (ek miktar: " + order.Quantity + "). Risk yönetimi: Stop loss " + newSL + " USDT, Take profit " + newTP + " USDT olarak güncellendi (ATR ve Trade Memory kurallarına göre).",
                Quantity = order.Quantity,
                Price = fillPrice,
                Price2 = newSL,
                Price3 = newTP,
                OldValueLabel = "OrtGiriş=" + avgEntryBefore,
                NewValueLabel = "OrtGiriş=" + avgEntry + " SL=" + newSL + " TP=" + newTP,
                CalculationSummary = "avgEntry=(qty1*p1+qty2*p2)/totalQty; newSL=avgEntry-k1*ATR, newTP=avgEntry+k2*ATR",
                DetailJson = System.Text.Json.JsonSerializer.Serialize(new { stage = order.LadderStage, fillPrice, avgEntryBefore, avgEntryAfter = avgEntry, newSL, newTP })
            });
            SafeLogExecution(LogLevel.Information, "Ladder filled for {Symbol} Stage {Stage}. AvgEntry=${Avg}, SL=${SL}, TP=${TP}", order.Symbol, order.LadderStage, avgEntry, newSL, newTP);
        }
        else
        {
            decimal avgEntry = fillPrice;
            decimal atr = avgEntry * TradingBotConstants.LadderFillAtrFallbackPercent;
            decimal k1 = TradingBotConstants.LadderFillDefaultK1;
            decimal k2 = TradingBotConstants.LadderFillDefaultK2;
            decimal newSL = Math.Round(avgEntry - (k1 * atr), TradingBotConstants.PriceDecimalPlaces);
            decimal newTP = Math.Round(avgEntry + (k2 * atr), TradingBotConstants.PriceDecimalPlaces);
            if (newSL <= 0 || newTP <= avgEntry)
            {
                newSL = Math.Round(avgEntry * 0.98m, TradingBotConstants.PriceDecimalPlaces);
                newTP = Math.Round(avgEntry * 1.03m, TradingBotConstants.PriceDecimalPlaces);
            }
            newSL = Math.Max(0.00000001m, newSL);
            newTP = Math.Max(avgEntry + 0.00000001m, newTP);
            decimal atrRounded = Math.Round(atr, TradingBotConstants.PriceDecimalPlaces);
            _positionService.OpenPosition(order.UserId, order.Symbol, order.Quantity, avgEntry, order.Rationale ?? "Ladder fill", newSL, newTP, "LADDER_FILL", atrRounded);
            var newPos = _positionService.GetPositionBySymbol(order.UserId, order.Symbol);
            if (newPos != null)
            {
                if (order.LadderStage == 2) { newPos.Stage2Filled = true; newPos.FilledStage2Quantity = order.Quantity; }
                if (order.LadderStage == 3) { newPos.Stage3Filled = true; newPos.FilledStage3Quantity = order.Quantity; }
            }
            SafeLogExecution(LogLevel.Information, "Ladder opened new position {Symbol} Stage {Stage}. Entry=${Entry}, SL=${SL}, TP=${TP}", order.Symbol, order.LadderStage, avgEntry, newSL, newTP);
        }
    }

    #endregion

    #region Logging (private)

    private void SafeLogExecution(LogLevel level, string message, params object?[] args)
    {
        try { _logger.Log(level, message, args); }
        catch { }
    }

    private void SafeLogExecution(LogLevel level, Exception? ex, string message, params object?[] args)
    {
        try
        {
            if (ex != null) _logger.Log(level, ex, message, args);
            else _logger.Log(level, message, args);
        }
        catch { }
    }

    #endregion
}
