using System.Text.RegularExpressions;

namespace MaskAL.Edge.EdgeSecurity.BotDefense;

/// <summary>
/// Bot imzası tanımı.
/// </summary>
public sealed class BotSignature
{
    public string SignatureId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? UserAgentPattern { get; init; }
    public Regex? CompiledUserAgentPattern { get; private set; }
    public BotCategory Category { get; init; }
    public bool ShouldBlock { get; init; } = true;
    public int TrustScore { get; init; }
    public IReadOnlyList<string>? KnownIpRanges { get; init; }
    public string Description { get; init; } = string.Empty;

    public void CompilePattern()
    {
        if (!string.IsNullOrEmpty(UserAgentPattern))
        {
            CompiledUserAgentPattern = new Regex(
                UserAgentPattern,
                RegexOptions.Compiled | RegexOptions.IgnoreCase,
                TimeSpan.FromMilliseconds(50));
        }
    }

    public bool MatchesUserAgent(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent) || CompiledUserAgentPattern == null)
            return false;

        try { return CompiledUserAgentPattern.IsMatch(userAgent); }
        catch (RegexMatchTimeoutException) { return false; }
    }
}

public enum BotCategory
{
    Unknown = 0, SearchEngineCrawler = 1, SeoTool = 2, MonitoringBot = 3,
    SocialMediaBot = 4, FeedReader = 5, MaliciousScraper = 10,
    CredentialStuffer = 11, SpamBot = 12, ScalperBot = 13,
    VulnerabilityScanner = 14, HeadlessBrowser = 15
}

public sealed class BotDetectionResult
{
    public bool IsBot { get; init; }
    public BotSignature? DetectedSignature { get; init; }
    public int BotScore { get; init; }
    public bool ShouldBlock { get; init; }
    public string? Reason { get; init; }

    public static BotDetectionResult Human() => new() { IsBot = false, BotScore = 0 };
    public static BotDetectionResult GoodBot(BotSignature sig) => new() { IsBot = true, DetectedSignature = sig, BotScore = 50, ShouldBlock = false, Reason = $"Good bot: {sig.Name}" };
    public static BotDetectionResult BadBot(BotSignature sig) => new() { IsBot = true, DetectedSignature = sig, BotScore = 100, ShouldBlock = true, Reason = $"Bad bot: {sig.Name}" };
    public static BotDetectionResult Suspicious(int score, string reason) => new() { IsBot = true, BotScore = score, ShouldBlock = score >= 70, Reason = reason };
}

public static class BotSignaturePresets
{
    public static IEnumerable<BotSignature> GetDefaultSignatures()
    {
        yield return new BotSignature { SignatureId = "GOOD_GOOGLE", Name = "Googlebot", UserAgentPattern = @"Googlebot", Category = BotCategory.SearchEngineCrawler, ShouldBlock = false, TrustScore = 100 };
        yield return new BotSignature { SignatureId = "GOOD_BING", Name = "Bingbot", UserAgentPattern = @"bingbot|msnbot", Category = BotCategory.SearchEngineCrawler, ShouldBlock = false, TrustScore = 100 };
        yield return new BotSignature { SignatureId = "GOOD_HEALTH", Name = "Health Check", UserAgentPattern = @"kube-probe|health[-_]?check", Category = BotCategory.MonitoringBot, ShouldBlock = false, TrustScore = 100 };
        yield return new BotSignature { SignatureId = "BAD_SCRAPER", Name = "Known Scraper", UserAgentPattern = @"scrapy|python-requests|urllib|wget|curl", Category = BotCategory.MaliciousScraper, ShouldBlock = true, TrustScore = -50 };
        yield return new BotSignature { SignatureId = "BAD_SCANNER", Name = "Vulnerability Scanner", UserAgentPattern = @"nikto|sqlmap|nmap|nuclei", Category = BotCategory.VulnerabilityScanner, ShouldBlock = true, TrustScore = -100 };
        yield return new BotSignature { SignatureId = "BAD_HEADLESS", Name = "Headless Browser", UserAgentPattern = @"HeadlessChrome|PhantomJS|Puppeteer", Category = BotCategory.HeadlessBrowser, ShouldBlock = true, TrustScore = -30 };
    }
}
