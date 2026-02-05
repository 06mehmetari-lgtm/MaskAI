using Microsoft.AspNetCore.Mvc;
using MaskAL.Domain.Trading.Application.PlaceOrder;
using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;
using MaskAL.Domain.Trading.Domain.OrderManagement.Entities;

namespace MaskAl_UI.Controllers;

public class TradingController : Controller
{
    private readonly PlaceOrderUseCase _placeOrderUseCase;
    private readonly ILogger<TradingController> _logger;

    public TradingController(PlaceOrderUseCase placeOrderUseCase, ILogger<TradingController> logger)
    {
        _placeOrderUseCase = placeOrderUseCase;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new PlaceOrderModel());
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder(PlaceOrderModel model)
    {
        if (!ModelState.IsValid)
            return View("Index", model);

        try
        {
            // Basitlik için hardcoded değerler kullanıyoruz.
            // Gerçekte bunlar user context ve wallet'tan gelir.
            var command = new PlaceOrderCommand
            {
                UserId = Guid.NewGuid(),
                Exchange = ExchangeId.BinanceTR,
                Pair = TradingPair.BTC_USDT, // Demo için sabit
                OrderType = model.Side == "Buy" ? OrderType.Limit : OrderType.Limit, // UI'dan gelmiyor, limit varsayalım
                Side = model.Side == "Buy" ? OrderSide.Buy : OrderSide.Sell,
                Quantity = Quantity.Of(model.Quantity, Currency.BTC),
                LimitPrice = Price.Of(model.Price, TradingPair.BTC_USDT),
                
                // Risk parametreleri (Mock)
                AvailableBalance = Money.USDT(100000),
                DailyTradingVolume = Money.Zero(Currency.USDT),
                MaxDailyLimit = Money.USDT(1000000),
                MaxOrderSize = Money.USDT(50000),
                IsMarginEnabled = false,
                MarginRatio = 1.0m
            };

            var result = await _placeOrderUseCase.ExecuteAsync(command);

            if (result.IsSuccess)
            {
                ViewBag.SuccessMessage = $"Emir başarıyla iletildi! Emir ID: {result.OrderId}";
            }
            else
            {
                ViewBag.ErrorMessage = $"Emir reddedildi: {result.ErrorCode} - {result.ErrorMessage}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Emir verilirken hata oluştu");
            ViewBag.ErrorMessage = "Sistem hatası: " + ex.Message;
        }

        return View("Index", model);
    }
}

public class PlaceOrderModel
{
    public string Side { get; set; } = "Buy";
    public decimal Price { get; set; } = 95000;
    public decimal Quantity { get; set; } = 0.01m;
}
