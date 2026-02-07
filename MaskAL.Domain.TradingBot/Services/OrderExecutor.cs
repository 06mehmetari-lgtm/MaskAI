using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Emir gerçekleştirme motoru - Gerçek fiyatlarla sanal işlem
/// </summary>
public class OrderExecutor
{
    private readonly IBinanceRestClient _binanceClient;
    private readonly WalletService _walletService;
    private readonly PositionService _positionService;
    private readonly TradeHistoryService _tradeHistory;
    private readonly ILogger<OrderExecutor> _logger;
    
    private static readonly ConcurrentDictionary<int, Order> _orders = new();
    private static int _nextOrderId = 1;
    
    // Binance spot commission: %0.1
    private const decimal COMMISSION_RATE = 0.001m;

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

    /// <summary>
    /// Market order - Anında gerçekleşir. triggerSource: BUY'da kaynak; closeReason: SELL'de kapanış nedeni (STOP_LOSS, TAKE_PROFIT, MANUAL).
    /// </summary>
    public async Task<Order> ExecuteMarketOrderAsync(string userId, string symbol, OrderSide side, decimal quantity, string? triggerSource = null, string? closeReason = null)
    {
        var order = new Order
        {
            Id = _nextOrderId++,
            UserId = userId,
            Symbol = symbol,
            Type = OrderType.MARKET,
            Side = side,
            Quantity = quantity,
            Status = OrderStatus.PENDING
        };

        try
        {
            // 1. Gerçek fiyatı al
            var currentPrice = await _binanceClient.GetPriceAsync(symbol);
            
            // 2. Orderbook'tan slippage hesapla
            var orderbook = await _binanceClient.GetOrderBookAsync(symbol, 20);
            var slippage = CalculateSlippage(orderbook, side, quantity, currentPrice);
            
            // 3. Gerçekleşen fiyat
            var executedPrice = side == OrderSide.BUY 
                ? currentPrice + slippage 
                : currentPrice - slippage;
            
            // 4. Komisyon hesapla
            var commission = quantity * executedPrice * COMMISSION_RATE;
            
            // 5. Toplam maliyet
            var totalCost = (quantity * executedPrice) + commission;
            
            // 6. İşlemi gerçekleştir
            if (side == OrderSide.BUY)
            {
                // Bakiye kontrolü
                if (!_walletService.HasSufficientBalance(userId, totalCost))
                {
                    order.Status = OrderStatus.CANCELLED;
                    order.ErrorMessage = "Yetersiz bakiye";
                    _logger.LogWarning("Insufficient balance for {UserId}: Need ${Cost}, Have ${Balance}", 
                        userId, totalCost, _walletService.GetWallet(userId)?.CurrentBalance ?? 0);
                    return order;
                }
                
                // Pozisyon aç (Ultra Signature). triggerSource BOT_DISCOVERED = Scanner otomatik alım
                _positionService.OpenPosition(userId, symbol, quantity, executedPrice, order.Rationale, 0, 0, triggerSource ?? "MANUAL");
                
                // Bakiyeden düş
                _walletService.UpdateBalance(userId, -totalCost);
            }
            else // SELL
            {
                // Pozisyon kontrolü
                var position = _positionService.GetPositionBySymbol(userId, symbol);
                if (position == null || position.Quantity < quantity)
                {
                    order.Status = OrderStatus.CANCELLED;
                    order.ErrorMessage = "Yetersiz pozisyon";
                    _logger.LogWarning("Insufficient position for {UserId}: {Symbol}", userId, symbol);
                    return order;
                }
                
                // Trade kaydı oluştur (closeReason: STOP_LOSS, TAKE_PROFIT veya MANUAL)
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
                // PnL: gelir - maliyet - satış komisyonu (matematiksel tutarlı)
                var revenue = quantity * executedPrice;
                var cost = quantity * position.EntryPrice;
                trade.RealizedPnL = revenue - cost - commission;
                trade.RealizedPnLPercent = cost > 0 ? (trade.RealizedPnL / cost) * 100 : 0;
                
                // Trade'i kaydet
                _tradeHistory.AddTrade(trade);
                
                // Pozisyonu kapat
                _positionService.ClosePosition(position.Id);
                
                // Bakiyeye ekle
                _walletService.UpdateBalance(userId, revenue - commission);
            }
            
            // 7. Order'ı güncelle
            order.ExecutedPrice = executedPrice;
            order.Commission = commission;
            order.Slippage = slippage;
            order.Status = OrderStatus.FILLED;
            order.ExecutedAt = DateTime.UtcNow;
            
            _orders[order.Id] = order;
            
            _logger.LogInformation("Market order executed: {Side} {Symbol} x{Qty} @ ${Price}, Commission: ${Comm}", 
                side, symbol, quantity, executedPrice, commission);
            
            // 8. Wallet total value güncelle
            var positionValue = _positionService.GetTotalPositionValue(userId);
            _walletService.UpdateTotalValue(userId, positionValue);
            
            return order;
        }
        catch (Exception ex)
        {
            order.Status = OrderStatus.CANCELLED;
            order.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Market order failed: {Symbol}", symbol);
            return order;
        }
    }

    /// <summary>
    /// Slippage hesapla (orderbook derinliğine göre)
    /// </summary>
    private decimal CalculateSlippage(OrderBook orderbook, OrderSide side, decimal quantity, decimal marketPrice)
    {
        var levels = side == OrderSide.BUY ? orderbook.Asks : orderbook.Bids;
        
        if (!levels.Any()) return marketPrice * 0.001m; // %0.1 default
        
        decimal remainingQty = quantity;
        decimal totalCost = 0;
        
        foreach (var level in levels.Take(10))
        {
            if (remainingQty <= 0) break;
            
            var qtyAtLevel = Math.Min(remainingQty, level.Quantity);
            totalCost += qtyAtLevel * level.Price;
            remainingQty -= qtyAtLevel;
        }
        
        if (remainingQty > 0)
        {
            // Orderbook derinliği yetersiz, daha fazla slippage
            return marketPrice * 0.005m; // %0.5
        }
        
        var avgPrice = totalCost / quantity;
        return Math.Abs(avgPrice - marketPrice);
    }

    /// <summary>
    /// Kademeli Giriş (Laddered Entry) - 3 Aşamalı OTE Girişi. triggerSource BOT_DISCOVERED = Scanner A/AA/AAA otomatik alım.
    /// İlk market emri başarılıysa o Order döner (ReceiveBotBuy bildirimi için).
    /// </summary>
    public async Task<Order?> ExecuteLadderedOrderAsync(string userId, CoinAnalysis analysis, string? triggerSource = null)
    {
        // Kademe 1: Market (%40 miktar)
        decimal qty1 = analysis.RecommendedQuantity * 0.4m;
        var order1 = await ExecuteMarketOrderAsync(userId, analysis.Symbol, OrderSide.BUY, qty1, triggerSource, null);
        order1.Rationale = analysis.Rationale;
        if (order1.Status != OrderStatus.FILLED)
            return null;

        // Pozisyona SL/TP ata; FAZ 5: InitialStopLoss = StopLoss (trailing orijinal stop'u ezmez); borsa hassasiyetinde yuvarla
        var pos = _positionService.GetPositionBySymbol(userId, analysis.Symbol);
        if (pos != null && analysis.StopLoss > 0 && analysis.TakeProfit > 0)
        {
            decimal sl = Math.Round(analysis.StopLoss, TradingBotConstants.PriceDecimalPlaces);
            decimal tp = Math.Round(analysis.TakeProfit, TradingBotConstants.PriceDecimalPlaces);
            pos.StopLoss = sl;
            pos.InitialStopLoss = sl;
            pos.TakeProfit = tp;
            _logger.LogInformation("Position {Symbol} SL/TP set: SL=${SL}, TP=${TP}", analysis.Symbol, pos.StopLoss, pos.TakeProfit);
        }

        // Kademe 2: OTE Mid (%30 miktar - Limit)
        decimal price2 = analysis.CurrentPrice * 0.995m; // %0.5 geri çekilme
        var order2 = new Order {
            Id = _nextOrderId++,
            UserId = userId,
            Symbol = analysis.Symbol,
            Type = OrderType.LIMIT,
            Side = OrderSide.BUY,
            Quantity = analysis.RecommendedQuantity * 0.3m,
            LimitPrice = price2,
            IsLadderOrder = true,
            LadderStage = 2,
            Rationale = "OTE Mid-Point Entry",
            Status = OrderStatus.PENDING
        };
        _orders[order2.Id] = order2;

        // Kademe 3: OTE Deep (%30 miktar - Limit)
        decimal price3 = analysis.CurrentPrice * 0.985m; // %1.5 geri çekilme
        var order3 = new Order {
            Id = _nextOrderId++,
            UserId = userId,
            Symbol = analysis.Symbol,
            Type = OrderType.LIMIT,
            Side = OrderSide.BUY,
            Quantity = analysis.RecommendedQuantity * 0.3m,
            LimitPrice = price3,
            IsLadderOrder = true,
            LadderStage = 3,
            Rationale = "OTE Deep-Point Entry",
            Status = OrderStatus.PENDING
        };
        _orders[order3.Id] = order3;

        _logger.LogInformation("Laddered Entry initialized for {Symbol}: 3 stages placed.", analysis.Symbol);
        return order1;
    }

    /// <summary>
    /// Bekleyen limit emirlerini gerçekleşen fiyatlara göre simüle et
    /// </summary>
    public async Task ProcessPendingLadderOrdersAsync()
    {
        var pendingOrders = _orders.Values.Where(o => o.Status == OrderStatus.PENDING && o.Type == OrderType.LIMIT).ToList();
        foreach (var order in pendingOrders)
        {
            try {
                var currentPrice = await _binanceClient.GetPriceAsync(order.Symbol);
                if ((order.Side == OrderSide.BUY && currentPrice <= order.LimitPrice) ||
                    (order.Side == OrderSide.SELL && currentPrice >= order.LimitPrice))
                {
                    // Emri gerçekleştir
                    order.Status = OrderStatus.FILLED;
                    order.ExecutedPrice = currentPrice;
                    order.ExecutedAt = DateTime.UtcNow;
                    
                    // Pozisyonu güncelle veya yeni ekle
                    var pos = _positionService.GetPositionBySymbol(order.UserId, order.Symbol);
                    if (pos != null) {
                        // Ortalama maliyet hesapla (Mevcut logic basitleştirilmiş)
                        decimal totalQty = pos.Quantity + order.Quantity;
                        pos.EntryPrice = ((pos.Quantity * pos.EntryPrice) + (order.Quantity * currentPrice)) / totalQty;
                        pos.Quantity = totalQty;
                        _logger.LogInformation("Ladder filled for {Symbol} Stage {Stage}. New Avg Price: ${Price}", order.Symbol, order.LadderStage, pos.EntryPrice);
                    } else {
                        _positionService.OpenPosition(order.UserId, order.Symbol, order.Quantity, currentPrice, order.Rationale, 0, 0);
                    }
                }
            } catch (Exception ex) {
                _logger.LogError(ex, "Error processing limit order {OrderId}", order.Id);
            }
        }
    }

    /// <summary>
    /// Tüm emirleri al
    /// </summary>
    public List<Order> GetOrders(string userId)
    {
        return _orders.Values
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
    }

    /// <summary>
    /// Son N emri al
    /// </summary>
    public List<Order> GetRecentOrders(string userId, int count = 10)
    {
        return GetOrders(userId).Take(count).ToList();
    }
}
