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

    // ─── Arka plan ───
    public int BackgroundRiskIntervalSec { get; set; } = 20;
}
