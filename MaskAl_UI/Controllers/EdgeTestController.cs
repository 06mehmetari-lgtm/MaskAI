using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaskAl_UI.Controllers;

public class EdgeTestController : Controller
{
    public IActionResult Index() => View();

    public async Task<IActionResult> RateLimitTest()
    {
        // This endpoint is just a dummy to hit repeatedly
        await Task.Delay(10);
        return Content("Request Success");
    }

    [Authorize]
    public IActionResult ProtectedDashboard()
    {
        return View();
    }
}
