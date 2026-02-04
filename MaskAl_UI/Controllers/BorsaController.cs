using Microsoft.AspNetCore.Mvc;
using MaskAL.Domain.Borsa.Application.Services;

namespace MaskAl_UI.Controllers;

public class BorsaController : Controller
{
    private readonly IBorsaDataProvider _borsaProvider;
    
    // BIST 30 top companies
    private static readonly HashSet<string> Bist30 = new()
    {
        "THYAO", "GARAN", "AKBNK", "ISCTR", "YKBNK", "SAHOL", "KCHOL", "TUPRS", "EREGL", "ASELS",
        "BIMAS", "SISE", "PETKM", "KRDMD", "TTKOM", "HALKB", "VAKBN", "ENKAI", "TCELL", "PGSUS",
        "SODA", "TAVHL", "KOZAL", "KOZAA", "ARCLK", "TOASO", "FROTO", "DOHOL", "MGROS", "SOKM"
    };
    
    // BIST 50 (includes BIST 30 + 20 more)
    private static readonly HashSet<string> Bist50 = new(Bist30)
    {
        "VESTL", "TTRAK", "AEFES", "ULKER", "OTKAR", "ALARK", "EKGYO", "AKSEN", "AKENR", "ZOREN",
        "GUBRF", "BRISA", "DOAS", "LOGO", "NETAS", "AYGAZ", "ANACM", "TRKCM", "CEMTS", "IHLAS"
    };

    public BorsaController(IBorsaDataProvider borsaProvider)
    {
        _borsaProvider = borsaProvider;
    }

    public IActionResult Index(string? sektor, string? siralama)
    {
        ViewBag.Sektorler = new List<string>();
        ViewBag.SecilenSektor = sektor ?? "Tümü";
        ViewBag.Siralama = siralama ?? "degisim-azalan";
        
        return View(new List<MaskAL.Domain.Borsa.Domain.Entities.Hisse>());
    }

    [HttpGet]
    public async Task<IActionResult> GetHisseler(int skip = 0, int take = 20, string? sektor = null, string? siralama = null, string? bist = null)
    {
        try
        {
            var allHisseler = await _borsaProvider.GetHisselerAsync();

            // BIST Index Filter
            if (!string.IsNullOrEmpty(bist) && bist != "Tümü")
            {
                allHisseler = bist switch
                {
                    "BIST30" => allHisseler.Where(h => Bist30.Contains(h.Sembol)).ToList(),
                    "BIST50" => allHisseler.Where(h => Bist50.Contains(h.Sembol)).ToList(),
                    "BIST100" => allHisseler.Take(100).ToList(),
                    _ => allHisseler
                };
            }

            // Sektör Filtresi
            if (!string.IsNullOrEmpty(sektor) && sektor != "Tümü")
            {
                allHisseler = allHisseler.Where(h => h.Sektor == sektor).ToList();
            }

            // Sıralama
            allHisseler = siralama switch
            {
                "degisim-artan" => allHisseler.OrderBy(h => h.Degisim.Deger).ToList(),
                "degisim-azalan" => allHisseler.OrderByDescending(h => h.Degisim.Deger).ToList(),
                "fiyat-artan" => allHisseler.OrderBy(h => h.GuncelFiyat.Deger).ToList(),
                "fiyat-azalan" => allHisseler.OrderByDescending(h => h.GuncelFiyat.Deger).ToList(),
                "hacim-artan" => allHisseler.OrderBy(h => h.Hacim.Hacim).ToList(),
                "hacim-azalan" => allHisseler.OrderByDescending(h => h.Hacim.Hacim).ToList(),
                _ => allHisseler.OrderByDescending(h => h.Degisim.Deger).ToList()
            };

            // Pagination
            var pagedHisseler = allHisseler.Skip(skip).Take(take).ToList();
            var sektorler = allHisseler.Select(h => h.Sektor).Distinct().OrderBy(s => s).ToList();

            return Json(new
            {
                hisseler = pagedHisseler,
                sektorler = sektorler,
                total = allHisseler.Count,
                hasMore = skip + take < allHisseler.Count
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                error = true,
                message = ex.Message,
                hisseler = new List<object>(),
                sektorler = new List<string>(),
                total = 0,
                hasMore = false
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrEmpty(id)) return RedirectToAction("Index");
        
        var hisse = await _borsaProvider.GetHisseAsync(id);
        if (hisse == null) return NotFound();
        
        return View(hisse);
    }

    [HttpGet]
    public async Task<IActionResult> GetHistory(string sembol)
    {
        var history = await _borsaProvider.GetHistoryAsync(sembol);
        return Json(new { success = true, data = history });
    }
}
