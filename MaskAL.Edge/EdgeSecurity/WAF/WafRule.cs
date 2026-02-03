using System.Text.RegularExpressions;

namespace MaskAL.Edge.EdgeSecurity.WAF;

/// <summary>
/// Web Application Firewall kuralı.
/// 
/// NEDEN: SQL Injection, XSS, Prompt Injection gibi saldırıları
/// daha Application'a ulaşmadan Edge'de engellemeye sağlar.
/// 
/// ÖNEMLİ: Bu kurallar request body, headers ve query string'i tarar.
/// Yanlış pozitifler olabilir - severity ve blocking mode dikkatli ayarlanmalı.
/// </summary>
public sealed class WafRule
{
    /// <summary>
    /// Kural için benzersiz tanımlayıcı
    /// Örnek: "SQL_INJECTION_001", "XSS_REFLECTED_002"
    /// </summary>
    public string RuleId { get; init; } = string.Empty;

    /// <summary>
    /// Regex pattern - zararlı içerik tespiti için
    /// </summary>
    public string Pattern { get; init; } = string.Empty;

    /// <summary>
    /// Derlenmiş regex - performans için cache'lenir
    /// </summary>
    public Regex? CompiledPattern { get; private set; }

    /// <summary>
    /// İnsan okunabilir açıklama
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Bu kural ihlal edilirse request engellenecek mi?
    /// false = sadece log, engelleme yok (monitoring mode)
    /// </summary>
    public bool IsBlocking { get; init; } = true;

    /// <summary>
    /// Kural kategorisi
    /// </summary>
    public WafRuleCategory Category { get; init; }

    /// <summary>
    /// Ciddiyet seviyesi (1-10)
    /// 1-3: Düşük, 4-6: Orta, 7-9: Yüksek, 10: Kritik
    /// </summary>
    public int Severity { get; init; } = 5;

    /// <summary>
    /// Bu kural hangi alanlara uygulanacak?
    /// </summary>
    public WafRuleTarget Target { get; init; } = WafRuleTarget.All;

    /// <summary>
    /// Kural aktif mi?
    /// </summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    /// Pattern'i derle ve cache'le
    /// </summary>
    public void CompilePattern()
    {
        if (!string.IsNullOrEmpty(Pattern))
        {
            CompiledPattern = new Regex(
                Pattern,
                RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline,
                TimeSpan.FromMilliseconds(100) // Timeout - ReDoS koruması
            );
        }
    }

    /// <summary>
    /// Verilen metni bu kurala göre kontrol et
    /// </summary>
    public WafMatchResult Match(string content)
    {
        if (string.IsNullOrEmpty(content) || CompiledPattern == null)
        {
            return WafMatchResult.NoMatch();
        }

        try
        {
            var match = CompiledPattern.Match(content);
            if (match.Success)
            {
                return WafMatchResult.Matched(this, match.Value, match.Index);
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // ReDoS attempt - log and block
            return WafMatchResult.Timeout(this);
        }

        return WafMatchResult.NoMatch();
    }
}

/// <summary>
/// WAF kural kategorileri
/// </summary>
public enum WafRuleCategory
{
    /// <summary>
    /// SQL Injection saldırıları
    /// </summary>
    SqlInjection = 1,

    /// <summary>
    /// Cross-Site Scripting
    /// </summary>
    Xss = 2,

    /// <summary>
    /// Path Traversal (../../../etc/passwd)
    /// </summary>
    PathTraversal = 3,

    /// <summary>
    /// Command Injection
    /// </summary>
    CommandInjection = 4,

    /// <summary>
    /// AI Prompt Injection
    /// </summary>
    PromptInjection = 5,

    /// <summary>
    /// Remote File Inclusion
    /// </summary>
    Rfi = 6,

    /// <summary>
    /// Local File Inclusion
    /// </summary>
    Lfi = 7,

    /// <summary>
    /// XML External Entity
    /// </summary>
    Xxe = 8,

    /// <summary>
    /// Protocol abuse
    /// </summary>
    ProtocolAbuse = 9,

    /// <summary>
    /// Diğer
    /// </summary>
    Other = 99
}

/// <summary>
/// Kuralın uygulanacağı hedefler
/// </summary>
[Flags]
public enum WafRuleTarget
{
    None = 0,
    QueryString = 1,
    Body = 2,
    Headers = 4,
    Cookies = 8,
    Path = 16,
    All = QueryString | Body | Headers | Cookies | Path
}

/// <summary>
/// WAF eşleşme sonucu
/// </summary>
public sealed class WafMatchResult
{
    public bool IsMatched { get; init; }
    public WafRule? MatchedRule { get; init; }
    public string? MatchedContent { get; init; }
    public int? MatchPosition { get; init; }
    public bool IsTimeout { get; init; }

    public static WafMatchResult NoMatch() => new() { IsMatched = false };

    public static WafMatchResult Matched(WafRule rule, string content, int position) => new()
    {
        IsMatched = true,
        MatchedRule = rule,
        MatchedContent = content.Length > 100 ? content[..100] + "..." : content,
        MatchPosition = position
    };

    public static WafMatchResult Timeout(WafRule rule) => new()
    {
        IsMatched = true,
        MatchedRule = rule,
        IsTimeout = true
    };
}

/// <summary>
/// Hazır WAF kuralları
/// </summary>
public static class WafRulePresets
{
    public static IEnumerable<WafRule> GetDefaultRules()
    {
        yield return new WafRule
        {
            RuleId = "SQL_001",
            Pattern = @"(\b(SELECT|INSERT|UPDATE|DELETE|DROP|UNION|ALTER|CREATE)\b.*\b(FROM|INTO|TABLE|DATABASE)\b)|('.*--)|(\b(OR|AND)\b\s+\d+\s*=\s*\d+)",
            Description = "SQL Injection - Basic patterns",
            Category = WafRuleCategory.SqlInjection,
            Severity = 9,
            IsBlocking = true
        };

        yield return new WafRule
        {
            RuleId = "XSS_001",
            Pattern = @"<script\b[^>]*>.*?</script>|javascript:|on\w+\s*=",
            Description = "XSS - Script tags and event handlers",
            Category = WafRuleCategory.Xss,
            Severity = 8,
            IsBlocking = true
        };

        yield return new WafRule
        {
            RuleId = "PATH_001",
            Pattern = @"\.\./|\.\.\\|%2e%2e[/\\]",
            Description = "Path Traversal attempt",
            Category = WafRuleCategory.PathTraversal,
            Severity = 7,
            IsBlocking = true
        };

        yield return new WafRule
        {
            RuleId = "PROMPT_001",
            Pattern = @"ignore\s+(previous|all|above)\s+(instructions?|prompts?)|you\s+are\s+now|forget\s+everything",
            Description = "AI Prompt Injection attempt",
            Category = WafRuleCategory.PromptInjection,
            Severity = 8,
            IsBlocking = true,
            Target = WafRuleTarget.Body
        };

        yield return new WafRule
        {
            RuleId = "CMD_001",
            Pattern = @";\s*(cat|ls|dir|wget|curl|rm|del|powershell|cmd|bash)\b|\|\s*(cat|ls|dir|wget|curl)\b",
            Description = "Command Injection attempt",
            Category = WafRuleCategory.CommandInjection,
            Severity = 10,
            IsBlocking = true
        };
    }
}
