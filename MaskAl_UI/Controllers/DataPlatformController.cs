using Microsoft.AspNetCore.Mvc;
using MaskAL.DataPlatform.Services;
using MaskAL.DataPlatform.TimeSeriesDB.MarketTicks;

namespace MaskAl_UI.Controllers;

public class DataPlatformController : Controller
{
    private readonly DataService _dataService;

    public DataPlatformController(DataService dataService)
    {
        _dataService = dataService;
    }

    public async Task<IActionResult> Index(string symbol = "BTCUSDT")
    {
        var historicalData = await _dataService.GetHistoricalTicksAsync(symbol);
        ViewBag.SelectedSymbol = symbol;
        return View(historicalData);
    }
}
