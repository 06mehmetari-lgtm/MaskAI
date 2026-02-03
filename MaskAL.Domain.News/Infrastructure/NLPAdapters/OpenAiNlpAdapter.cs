using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MaskAL.Domain.News.Domain.EventDrivenSignals.NewsAggregation.NLPProcessing.Services;
using MaskAL.Domain.News.Domain.SentimentScoring.ValueObjects;

namespace MaskAL.Domain.News.Infrastructure.NLPAdapters;

/// <summary>
/// OpenAI modellerini kullanarak metin analizi yapan NLP adaptörü.
/// </summary>
public class OpenAiNlpAdapter : INlpEngine
{
    private readonly HttpClient _httpClient;
    private const string ApiUrl = "https://api.openai.com/v1/chat/completions";
    public string ModelName => "gpt-4o";

    public OpenAiNlpAdapter(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Metni analiz eder ve JSON formatında duygu skoru döner.
    /// </summary>
    public async Task<SentimentScore> AnalyzeSentimentAsync(string text)
    {
        var prompt = $"Aşağıdaki finansal haberi analiz et ve sonucu sadece şu JSON formatında ver: " +
                     $"{{\"Polarity\": -1.0 ile 1.0 arası, \"Subjectivity\": 0.0 ile 1.0 arası, \"Confidence\": 0.0 ile 1.0 arası}}\n\nHaber: {text}";

        var response = await CallOpenAiAsync(prompt);

        // JSON içinden SentimentScore oluşturulur (Hata yönetimi gerçek projede eklenmelidir)
        using var doc = JsonDocument.Parse(response);
        var root = doc.RootElement;

        return new SentimentScore
        {
            Polarity = root.GetProperty("Polarity").GetDouble(),
            Subjectivity = root.GetProperty("Subjectivity").GetDouble(),
            Confidence = root.GetProperty("Confidence").GetDouble()
        };
    }

    /// <summary>
    /// Metin içindeki borsa sembollerini (Ticker) çıkarır.
    /// </summary>
    public async Task<IEnumerable<string>> ExtractEntitiesAsync(string text)
    {
        var prompt = $"Bu metinde geçen borsa sembollerini (ticker) virgülle ayırarak liste şeklinde ver. " +
                     $"Sadece sembolleri yaz (Örn: THYAO, BTC, AAPL). Metin: {text}";

        var response = await CallOpenAiAsync(prompt);
        return response.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim().ToUpper());
    }

    public async Task<string> SummarizeTextAsync(string text, int maxSentences = 3)
    {
        var prompt = $"Aşağıdaki haberi en fazla {maxSentences} cümlede özetle:\n\n{text}";
        return await CallOpenAiAsync(prompt);
    }

    public async Task<string> DetectLanguageAsync(string text)
    {
        var prompt = $"Bu metnin dilini sadece dil kodu olarak yaz (Örn: tr, en):\n\n{text}";
        return await CallOpenAiAsync(prompt);
    }

    private async Task<string> CallOpenAiAsync(string prompt)
    {
        var requestBody = new
        {
            model = ModelName,
            messages = new[] { new { role = "user", content = prompt } },
            temperature = 0.1 // Daha tutarlı ve deterministik sonuçlar için düşük tutulur
        };

        var response = await _httpClient.PostAsJsonAsync(ApiUrl, requestBody);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim() ?? string.Empty;
    }
}