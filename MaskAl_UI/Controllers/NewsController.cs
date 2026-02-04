using Microsoft.AspNetCore.Mvc;
using MaskAL.Domain.News.Application.Services;
using MaskAL.Domain.News.Domain.NewsAggregation.Entities;

namespace MaskAl_UI.Controllers;

public class NewsController : Controller
{
    private readonly NewsService _newsService;
    private readonly ILogger<NewsController> _logger;

    public NewsController(NewsService newsService, ILogger<NewsController> logger)
    {
        _newsService = newsService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            var news = await _newsService.GetMarketNewsAsync();
            return View(news);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Haberler çekilirken hata oluştu.");
            ViewBag.Error = "Haber servisine şu anda ulaşılamıyor.";
            return View(new List<NewsArticle>());
        }
    }
}
