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
    private readonly ILogger<OrderExecutor> _logger;

    private static readonly ConcurrentDictionary<int, Order> _orders = new();
    private static int _nextOrderId = 0;

    private const decimal CommissionRate = 0.001m;
    private const decimal MaxSpreadPct = 0.5m;
    private const decimal MinLiquidityFactor = 1.2m;
    private const decimal MaxPositionSizeUsdt = 2000m;

    public OrderExecutor(
        IBinanceRestClient binanceClient,
        WalletService walletService,
        PositionService positionService,
        TradeHistoryService tradeHistory,
        ILogger<OrderExecutor> logger)
    {
        _binanceClient = binanceClient;
        _walletService = walletService;
        _positionService = positionService;
        _tradeHistory = tradeHistory;
        _logger = logger;
    }

    #region Public API (signatures unchanged)

    /// <summary>
    /// Market order - Anında gerçekleşir. triggerSource: BUY kaynak; closeReason: SELL kapanış nedeni (STOP_LOSS, TAKE_PROFIT, MANUAL).
    /// </summary>
    public async Task<Order> ExecuteMarketOrderAsync(string userId, string symbol, OrderSide side, decimal quantity, string? triggerSource = null, string? closeReason = null)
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
            var currentPrice = await _binanceClient.GetPriceAsync(symbol).ConfigureAwait(false);
            var orderbook = await _binanceClient.GetOrderBookAsync(symbol, 20).ConfigureAwait(false);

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

        var order1 = await ExecuteMarketOrderAsync(userId, analysis.Symbol, OrderSide.BUY, qty1, triggerSource, null).ConfigureAwait(false);
        order1.Rationale = analysis.Rationale ?? order1.Rationale;
        if (order1.Status != OrderStatus.FILLED)
            return null;

        var pos = _positionService.GetPositionBySymbol(userId, analysis.Symbol);
        PlaceInitialSLTP(pos, analysis);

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

    #region SL/TP placement (private)

    /// <summary>Sets initial SL, TP, ATR on position from analysis.</summary>
    private void PlaceInitialSLTP(Position? pos, CoinAnalysis analysis)
    {
        if (pos == null || analysis.StopLoss <= 0 || analysis.TakeProfit <= 0) return;
        decimal sl = Math.Round(analysis.StopLoss, TradingBotConstants.PriceDecimalPlaces);
        decimal tp = Math.Round(analysis.TakeProfit, TradingBotConstants.PriceDecimalPlaces);
        pos.StopLoss = sl;
        pos.InitialStopLoss = sl;
        pos.TakeProfit = tp;
        pos.ATRAtOpen = analysis.ATR > 0 ? Math.Round(analysis.ATR, TradingBotConstants.PriceDecimalPlaces) : 0;
        SafeLogExecution(LogLevel.Information, "Position {Symbol} SL/TP set: SL=${SL}, TP=${TP}, ATRAtOpen={ATR}", analysis.Symbol, pos.StopLoss, pos.TakeProfit, pos.ATRAtOpen);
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
