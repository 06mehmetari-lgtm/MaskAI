namespace MaskAl_UI.Options;

/// <summary>
/// Global institutional-grade AI Quant TradingBot configuration contract.
/// TradingBot bölümü appsettings'ten okunur (TRADINGBOT rapor B.1 — opsiyonel override).
/// Varsayılan değerler <see cref="MaskAL.Domain.TradingBot.TradingBotConstants"/> ile uyumludur.
/// Doğrulama: <see cref="TradingBotOptionsValidator"/> ile uygulama başlarken kontrol edilir.
/// Phases 2, 7, 9, 10 depend on this model; existing property names and types are preserved.
/// </summary>
public class TradingBotOptions
{
    public const string SectionName = "TradingBot";

    #region 1) Engine Core

    /// <summary>Bot'un etkin olup olmadığı. false = yeni alım/satım yapılmaz.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Çalışma modu: Classic veya Quantum (ileride kullanım için).</summary>
    public string Mode { get; set; } = "Classic";

    /// <summary>Piyasa tarama aralığı (saniye).</summary>
    public int ScanIntervalSeconds { get; set; } = 60;

    /// <summary>Emir çalıştırma döngüsü aralığı (saniye).</summary>
    public int ExecutionIntervalSeconds { get; set; } = 20;

    #endregion

    #region 2) Portfolio & Capital Management

    /// <summary>Başlangıç bakiyesi (USDT) — raporlama ve limit hesaplarında kullanılır.</summary>
    public decimal InitialBalance { get; set; } = 0m;

    /// <summary>Maksimum eşzamanlı açık pozisyon.</summary>
    public int MaxOpenPositions { get; set; } = 20;

    /// <summary>Tek bir coine maksimum tahsis (portföy yüzdesi).</summary>
    public decimal MaxAllocationPerCoinPct { get; set; } = 20m;

    /// <summary>Sembol başına maksimum pozisyon büyüklüğü (USDT).</summary>
    public decimal MaxPositionSizeUsdt { get; set; } = 2000m;

    /// <summary>Minimum emir büyüklüğü (USDT) — güvenlik sınırı.</summary>
    public decimal MinOrderUsd { get; set; } = 10m;

    /// <summary>Tek emir maksimum büyüklük (USDT) — güvenlik sınırı.</summary>
    public decimal MaxOrderUsd { get; set; } = 5000m;

    #endregion

    #region 3) Risk Management

    /// <summary>İşlem başına risk (USDT); config override.</summary>
    public decimal RiskPerTradeUsdt { get; set; } = 100m;

    /// <summary>İşlem başına risk (bakiye yüzdesi); 0 ise USDT kullanılır.</summary>
    public decimal RiskPerTradePct { get; set; } = 0m;

    /// <summary>Günlük maksimum kayıp (bakiye yüzdesi); 0 ise DailyLossLimitUsdt kullanılır.</summary>
    public decimal MaxDailyLossPct { get; set; } = 0m;

    /// <summary>Maksimum drawdown (zirveden düşüş yüzdesi) — risk azaltma eşiği.</summary>
    public decimal MaxDrawdownPct { get; set; } = 15m;

    /// <summary>Portföy toplam risk üst sınırı (bakiye yüzdesi).</summary>
    public decimal MaxPortfolioRiskPct { get; set; } = 25m;

    /// <summary>Günlük maksimum kayıp (USDT); aşılırsa o gün yeni otomatik alım yapılmaz.</summary>
    public decimal DailyLossLimitUsdt { get; set; } = 500m;

    /// <summary>Günlük zarar limiti alternatifi: bakiyenin bu yüzdesi (örn. 5).</summary>
    public decimal DailyLossLimitPercentOfBalance { get; set; } = 5m;

    /// <summary>nATR bu eşiği aştığında risk tutarı düşürülür (volatil coinlerde 50 USDT).</summary>
    public decimal nATRThresholdForReducedRisk { get; set; } = 5m;

    /// <summary>Yüksek nATR (volatil) coinlerde işlem başına risk (USDT).</summary>
    public decimal RiskPerTradeHighVolatilityUsdt { get; set; } = 50m;

    #endregion

    #region 4) SL / TP Rules

    /// <summary>Varsayılan stop loss (girişe göre yüzde); 0 ise ATR tabanlı kullanılır.</summary>
    public decimal DefaultStopLossPct { get; set; } = 0m;

    /// <summary>Varsayılan take profit (girişe göre yüzde); 0 ise ATR tabanlı kullanılır.</summary>
    public decimal DefaultTakeProfitPct { get; set; } = 0m;

    /// <summary>Dinamik TP (ATR/ortalama hedef) kullanılsın mı.</summary>
    public bool EnableDynamicTP { get; set; } = true;

    /// <summary>Dinamik SL (ATR/volatilite) kullanılsın mı.</summary>
    public bool EnableDynamicSL { get; set; } = true;

    /// <summary>Stop loss ATR çarpanı alt sınırı (dar stop önleme; rapor C.4).</summary>
    public decimal K1Min { get; set; } = 1.8m;

    /// <summary>Düşük volatilite SL çarpanı.</summary>
    public decimal K1LowVol { get; set; } = 1.8m;

    /// <summary>Normal volatilite SL çarpanı.</summary>
    public decimal K1Normal { get; set; } = 2.0m;

    /// <summary>Yüksek volatilite SL çarpanı.</summary>
    public decimal K1HighVol { get; set; } = 2.5m;

    /// <summary>TP/SL oranı alt sınırı (k2/k1 ≥ bu değer).</summary>
    public decimal MinRewardRiskRatio { get; set; } = 1.5m;

    #endregion

    #region 5) Trailing Stop Engine

    /// <summary>İz süren stop kullanılsın mı.</summary>
    public bool EnableTrailingStop { get; set; } = true;

    /// <summary>Trailing stop'un devreye girmesi için minimum kâr (girişe göre yüzde).</summary>
    public decimal TrailingActivationPercent { get; set; } = 1.0m;

    /// <summary>Zirveden aşağı trailing mesafesi (yüzde).</summary>
    public decimal TrailingPercentBelowPeak { get; set; } = 1.5m;

    /// <summary>Trailing aktivasyon eşiği (yüzde) — TrailingActivationPercent ile aynı mantık.</summary>
    public decimal TrailingActivationPct { get; set; } = 1.0m;

    /// <summary>Trailing mesafe (zirveden yüzde) — TrailingPercentBelowPeak ile uyumlu.</summary>
    public decimal TrailingDistancePct { get; set; } = 1.5m;

    /// <summary>Trailing adım (minimum hareket yüzdesi).</summary>
    public decimal TrailingStepPct { get; set; } = 0.25m;

    #endregion

    #region 6) Laddered OTE Execution

    /// <summary>Kademeli (OTE) giriş kullanılsın mı.</summary>
    public bool EnableLaddering { get; set; } = true;

    /// <summary>Kademe sayısı (örn. 3 = market + 2 limit).</summary>
    public int LadderCount { get; set; } = 3;

    /// <summary>Kademe 2 limit: giriş - (bu * ATR).</summary>
    public decimal LadderStage2AtrMult { get; set; } = 0.5m;

    /// <summary>Kademe 3 limit: giriş - (bu * ATR).</summary>
    public decimal LadderStage3AtrMult { get; set; } = 1.0m;

    /// <summary>ATR yok veya fiyat geçersizse kademe 2 için giriş * bu çarpan.</summary>
    public decimal LadderStage2FallbackPercent { get; set; } = 0.995m;

    /// <summary>ATR yok veya fiyat geçersizse kademe 3 için giriş * bu çarpan.</summary>
    public decimal LadderStage3FallbackPercent { get; set; } = 0.985m;

    /// <summary>Kademe tahsis yüzdeleri (virgülle ayrılmış, örn. "40,30,30"). Boş ise sabit 40/30/30 kullanılır.</summary>
    public string? LadderAllocationPercents { get; set; }

    /// <summary>Kademe giriş offset'leri (girişe göre yüzde, virgülle ayrılmış). Boş ise ATR tabanlı kullanılır.</summary>
    public string? LadderEntryOffsetsPct { get; set; }

    #endregion

    #region 7) AI Scoring / Institutional Filters

    /// <summary>AAA için minimum skor.</summary>
    public decimal MinScoreAaa { get; set; } = 85m;

    /// <summary>AAA için minimum R².</summary>
    public decimal MinR2Aaa { get; set; } = 0.75m;

    /// <summary>AA için minimum skor.</summary>
    public decimal MinScoreAa { get; set; } = 75m;

    /// <summary>AA için minimum R².</summary>
    public decimal MinR2Aa { get; set; } = 0.60m;

    /// <summary>A için minimum skor.</summary>
    public decimal MinScoreA { get; set; } = 70m;

    /// <summary>A için minimum R².</summary>
    public decimal MinR2A { get; set; } = 0.50m;

    /// <summary>B için minimum skor.</summary>
    public decimal MinScoreB { get; set; } = 50m;

    /// <summary>Otomatik alım için minimum skor (tek eşik); 0 ise MinScoreAa/AAA kullanılır.</summary>
    public decimal MinScoreToBuy { get; set; } = 0m;

    /// <summary>Çalıştırma için minimum güven (0–1); 0 ise devre dışı.</summary>
    public decimal MinConfidenceToExecute { get; set; } = 0m;

    /// <summary>AAA için BOS (Break of Structure) zorunlu mu.</summary>
    public bool RequireBOSForAAA { get; set; } = true;

    /// <summary>Giriş için FVG onayı zorunlu mu.</summary>
    public bool RequireFVGConfirmation { get; set; } = false;

    /// <summary>Giriş kalitesi: 1h/4h skor minimum.</summary>
    public decimal ScoreMultiTimeframeMin { get; set; } = 65m;

    /// <summary>Hacim onayı oranı (recent/avg).</summary>
    public decimal VolumeConfirmRatio { get; set; } = 1.2m;

    /// <summary>Z-Score üst sınırı (aşırı tepe filtresi).</summary>
    public decimal ZScoreMaxForEntry { get; set; } = 2.0m;

    /// <summary>AA için minimum ADX.</summary>
    public decimal ADXMinForAa { get; set; } = 20m;

    #endregion

    #region 8) Liquidity / Spread Safety

    /// <summary>Minimum 24s hacim (USDT) — sembol işleme alınır mı.</summary>
    public decimal MinVolume24hUsd { get; set; } = 1_000_000m;

    /// <summary>Maksimum spread (yüzde) — girişte izin verilen spread.</summary>
    public decimal MaxSpreadPct { get; set; } = 0.5m;

    /// <summary>Minimum order book derinliği (USDT).</summary>
    public decimal MinOrderBookDepthUsd { get; set; } = 50_000m;

    #endregion

    #region 9) Cooldowns & Anti-Spam

    /// <summary>Cooling-off: bu sembolde son X dakikada kapanan varsa alım yapılmaz.</summary>
    public int CoolingOffMinutes { get; set; } = 60;

    /// <summary>Alım sonrası bekleme (saniye) — aynı sembol.</summary>
    public int CooldownAfterBuySeconds { get; set; } = 5;

    /// <summary>Satım sonrası bekleme (saniye) — aynı sembol.</summary>
    public int CooldownAfterSellSeconds { get; set; } = 5;

    /// <summary>Dakika başına maksimum işlenecek sinyal sayısı.</summary>
    public int MaxSignalsPerMinute { get; set; } = 10;

    #endregion

    #region 10) Logging & Diagnostics

    /// <summary>Gerekçe (rationale) loglansın mı.</summary>
    public bool EnableRationaleLogging { get; set; } = true;

    /// <summary>Emir çalıştırma denetim kaydı (audit) tutulsun mu.</summary>
    public bool EnableExecutionAudit { get; set; } = true;

    /// <summary>Tanılama seviyesi (0=kapalı, 1=minimal, 2=ayrıntılı).</summary>
    public int DiagnosticsLevel { get; set; } = 0;

    #endregion

    #region Arka plan (FAZ 7 — rapor B.3, C.7, §3.2, §4.2)

    /// <summary>Arka plan risk/kademe döngüsü aralığı (saniye).</summary>
    public int BackgroundRiskIntervalSec { get; set; } = 20;

    /// <summary>Arka plan görevinin çalıştığı kullanıcı (ProcessPendingLadderOrdersAsync, UpdateAllPositionPricesAsync, UpdatePositionsRiskAsync).</summary>
    public string BackgroundUserId { get; set; } = "demo_user";

    /// <summary>İlk çalıştırmadan önce beklenecek süre (saniye); uygulama ayağa kalktıktan sonra.</summary>
    public int BackgroundInitialDelaySec { get; set; } = 5;

    #endregion

    #region Kuantum Veri Hattı – En üst seviye tarama

    /// <summary>Market taramasında aynı anda analiz edilecek maksimum coin sayısı (paralellik). 0 = varsayılan 45. Binance rate limit’e göre 30–50 arası önerilir.</summary>
    public int ScanMaxDegreeOfParallelism { get; set; } = 45;

    /// <summary>Market taramasında taranacak coin sayısı. 0 = sınır yok (çekilen tüm coinler). &gt;0 = hacme göre ilk N coin (hızlı tur için).</summary>
    public int ScanTopN { get; set; } = 0;

    /// <summary>Portfolio taramasında (açık pozisyon + bekleyen emir) paralellik. 0 = varsayılan 28.</summary>
    public int ScanPortfolioParallelism { get; set; } = 28;

    /// <summary>Öncelik: hacme göre sıralamadan sonra fiyat değişimine göre sırala (yüksek hareket önce analiz edilir).</summary>
    public bool ScanPriorityByMomentum { get; set; } = true;

    /// <summary>429 (rate limit) alındığında beklenecek minimum süre (saniye). 0 = varsayılan/otomatik backoff.</summary>
    public int RateLimitBackoffSeconds { get; set; } = 0;

    /// <summary>429 sonrası maksimum bekleme (saniye); exponential backoff bu değeri aşmaz.</summary>
    public int RateLimitBackoffMaxSeconds { get; set; } = 60;

    #endregion
}
