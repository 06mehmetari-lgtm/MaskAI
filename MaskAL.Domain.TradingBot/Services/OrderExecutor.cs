using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MaskAL.Domain.TradingBot.Models;
using MaskAL.Domain.TradingBot.Interfaces;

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
    /// Market order - Anında gerçekleşir
    /// </summary>
    public async Task<Order> ExecuteMarketOrderAsync(string userId, string symbol, OrderSide side, decimal quantity)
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
                
                // Pozisyon aç
                _positionService.OpenPosition(userId, symbol, quantity, executedPrice);
                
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
                
                // Trade kaydı oluştur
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
                    CloseReason = "MANUAL"
                };
                
                // PnL hesapla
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
