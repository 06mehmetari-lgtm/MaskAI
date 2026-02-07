namespace MaskAl_UI.Options;

/// <summary>
/// TradingBot bölümü appsettings'ten okunur (TRADINGBOT rapor B.1 — opsiyonel override).
/// Varsayılan değerler <see cref="MaskAL.Domain.TradingBot.TradingBotConstants"/> ile aynıdır.
/// Doğrulama: <see cref="TradingBotOptionsValidator"/> ile uygulama başlarken kontrol edilir.
/// </summary>
public class TradingBotOptions
{
    public const string SectionName = "TradingBot";

    // ─── Rating eşikleri ───
    public decimal MinScoreAaa { get; set; } = 85m;
    public decimal MinR2Aaa { get; set; } = 0.75m;
    public decimal MinScoreAa { get; set; } = 75m;
    public decimal MinR2Aa { get; set; } = 0.60m;
    public decimal MinScoreA { get; set; } = 70m;
    public decimal MinR2A { get; set; } = 0.50m;
    public decimal MinScoreB { get; set; } = 50m;

    // ─── SL/TP ATR çarpanları ───
    public decimal K1Min { get; set; } = 1.8m;
    public decimal K1LowVol { get; set; } = 1.8m;
    public decimal K1Normal { get; set; } = 2.0m;
    public decimal K1HighVol { get; set; } = 2.5m;
    public decimal MinRewardRiskRatio { get; set; } = 1.5m;

    // ─── Risk ve pozisyon ───
    public decimal RiskPerTradeUsdt { get; set; } = 100m;
    public decimal MaxPositionSizeUsdt { get; set; } = 2000m;

    // ─── Kademe limit fiyatları ───
    public decimal LadderStage2AtrMult { get; set; } = 0.5m;
    public decimal LadderStage3AtrMult { get; set; } = 1.0m;
    /// <summary>ATR yok veya fiyat geçersizse kademe 2 için giriş * bu çarpan.</summary>
    public decimal LadderStage2FallbackPercent { get; set; } = 0.995m;
    /// <summary>ATR yok veya fiyat geçersizse kademe 3 için giriş * bu çarpan.</summary>
    public decimal LadderStage3FallbackPercent { get; set; } = 0.985m;

    // ─── Trailing stop ───
    public decimal TrailingActivationPercent { get; set; } = 1.0m;
    public decimal TrailingPercentBelowPeak { get; set; } = 1.5m;

    // ─── Arka plan (FAZ 7 — rapor B.3, C.7, §3.2, §4.2) ───
    /// <summary>Arka plan risk/kademe döngüsü aralığı (saniye).</summary>
    public int BackgroundRiskIntervalSec { get; set; } = 20;
    /// <summary>Arka plan görevinin çalıştığı kullanıcı (ProcessPendingLadderOrdersAsync, UpdateAllPositionPricesAsync, UpdatePositionsRiskAsync).</summary>
    public string BackgroundUserId { get; set; } = "demo_user";
    /// <summary>İlk çalıştırmadan önce beklenecek süre (saniye); uygulama ayağa kalktıktan sonra.</summary>
    public int BackgroundInitialDelaySec { get; set; } = 5;

    // ─── FAZ 9 — Kar odaklı (F.1, F.4, F.6, F.7) ───
    /// <summary>Maksimum eşzamanlı açık pozisyon.</summary>
    public int MaxOpenPositions { get; set; } = 20;
    /// <summary>Cooling-off: bu sembolde son X dakikada kapanan varsa alım yapılmaz.</summary>
    public int CoolingOffMinutes { get; set; } = 60;
    /// <summary>Giriş kalitesi: 1h/4h skor minimum.</summary>
    public decimal ScoreMultiTimeframeMin { get; set; } = 65m;
    /// <summary>Hacim onayı oranı (recent/avg).</summary>
    public decimal VolumeConfirmRatio { get; set; } = 1.2m;
    /// <summary>Z-Score üst sınırı (aşırı tepe filtresi).</summary>
    public decimal ZScoreMaxForEntry { get; set; } = 2.0m;
    /// <summary>AA için minimum ADX.</summary>
    public decimal ADXMinForAa { get; set; } = 20m;

    // ─── FAZ 10 — Kar odaklı: Günlük zarar limiti, nATR risk (F.2, F.3) ───
    /// <summary>Günlük maksimum kayıp (USDT); aşılırsa o gün yeni otomatik alım yapılmaz.</summary>
    public decimal DailyLossLimitUsdt { get; set; } = 500m;
    /// <summary>Günlük zarar limiti alternatifi: bakiyenin bu yüzdesi (örn. 5).</summary>
    public decimal DailyLossLimitPercentOfBalance { get; set; } = 5m;
    /// <summary>nATR bu eşiği aştığında risk tutarı düşürülür (volatil coinlerde 50 USDT).</summary>
    public decimal nATRThresholdForReducedRisk { get; set; } = 5m;
    /// <summary>Yüksek nATR (volatil) coinlerde işlem başına risk (USDT).</summary>
    public decimal RiskPerTradeHighVolatilityUsdt { get; set; } = 50m;
}
