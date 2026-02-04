using Microsoft.AspNetCore.Mvc;
using MaskAL.AI.Platform.SentimentAnalysis;
using MaskAL.Domain.News.Application.Services;

namespace MaskAl_UI.Controllers;

public class AIController : Controller
{
    private readonly MarketSentimentAnalyzer _sentimentAnalyzer;
    private readonly NewsService _newsService;

    public AIController(MarketSentimentAnalyzer sentimentAnalyzer, NewsService newsService)
    {
        _sentimentAnalyzer = sentimentAnalyzer;
        _newsService = newsService;
    }

    public async Task<IActionResult> Sentiment()
    {
        var news = await _newsService.GetMarketNewsAsync();
        
        var sentimentResults = news.Select(n => _sentimentAnalyzer.Analyze(n.Title)).ToList();
        
        return View(sentimentResults);
    }
}
