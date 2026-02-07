using Microsoft.Extensions.Options;

namespace MaskAl_UI.Options;

/// <summary>
/// TradingBot appsettings doğrulaması — hatalı değerler uygulama başlarken tespit edilir (Faz 2 üst seviye).
/// </summary>
public sealed class TradingBotOptionsValidator : IValidateOptions<TradingBotOptions>
{
    public ValidateOptionsResult Validate(string? name, TradingBotOptions options)
    {
        if (options == null)
            return ValidateOptionsResult.Fail("TradingBot options null.");

        var errors = new List<string>();

        // Skorlar 0–100
        CheckRange(errors, nameof(options.MinScoreAaa), options.MinScoreAaa, 0m, 100m);
        CheckRange(errors, nameof(options.MinScoreAa), options.MinScoreAa, 0m, 100m);
        CheckRange(errors, nameof(options.MinScoreA), options.MinScoreA, 0m, 100m);
        CheckRange(errors, nameof(options.MinScoreB), options.MinScoreB, 0m, 100m);

        // R² 0–1
        CheckRange(errors, nameof(options.MinR2Aaa), options.MinR2Aaa, 0m, 1m);
        CheckRange(errors, nameof(options.MinR2Aa), options.MinR2Aa, 0m, 1m);
        CheckRange(errors, nameof(options.MinR2A), options.MinR2A, 0m, 1m);

        // K1 / K2 makul aralık
        CheckRange(errors, nameof(options.K1Min), options.K1Min, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.K1LowVol), options.K1LowVol, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.K1Normal), options.K1Normal, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.K1HighVol), options.K1HighVol, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.MinRewardRiskRatio), options.MinRewardRiskRatio, 1.0m, 4.0m);

        // Risk ve pozisyon pozitif
        if (options.RiskPerTradeUsdt <= 0)
            errors.Add($"{nameof(options.RiskPerTradeUsdt)} must be > 0 (current: {options.RiskPerTradeUsdt}).");
        if (options.MaxPositionSizeUsdt <= 0)
            errors.Add($"{nameof(options.MaxPositionSizeUsdt)} must be > 0 (current: {options.MaxPositionSizeUsdt}).");

        // Kademe çarpanları pozitif
        if (options.LadderStage2AtrMult < 0 || options.LadderStage3AtrMult < 0)
            errors.Add("Ladder ATR multipliers must be >= 0.");
        if (options.LadderStage3AtrMult < options.LadderStage2AtrMult)
            errors.Add("LadderStage3AtrMult should be >= LadderStage2AtrMult (deeper discount for stage 3).");

        // Trailing
        CheckRange(errors, nameof(options.TrailingActivationPercent), options.TrailingActivationPercent, 0m, 100m);
        CheckRange(errors, nameof(options.TrailingPercentBelowPeak), options.TrailingPercentBelowPeak, 0.1m, 10m);

        // Arka plan (FAZ 7)
        if (options.BackgroundRiskIntervalSec < 5 || options.BackgroundRiskIntervalSec > 300)
            errors.Add($"{nameof(options.BackgroundRiskIntervalSec)} must be between 5 and 300 (current: {options.BackgroundRiskIntervalSec}).");
        if (string.IsNullOrWhiteSpace(options.BackgroundUserId))
            errors.Add($"{nameof(options.BackgroundUserId)} must be set for background risk/ladder processing.");
        if (options.BackgroundInitialDelaySec < 0 || options.BackgroundInitialDelaySec > 120)
            errors.Add($"{nameof(options.BackgroundInitialDelaySec)} must be between 0 and 120 (current: {options.BackgroundInitialDelaySec}).");

        // FAZ 9
        if (options.MaxOpenPositions < 1 || options.MaxOpenPositions > 100)
            errors.Add($"{nameof(options.MaxOpenPositions)} must be between 1 and 100 (current: {options.MaxOpenPositions}).");
        if (options.CoolingOffMinutes < 0 || options.CoolingOffMinutes > 1440)
            errors.Add($"{nameof(options.CoolingOffMinutes)} must be between 0 and 1440 (current: {options.CoolingOffMinutes}).");
        CheckRange(errors, nameof(options.ScoreMultiTimeframeMin), options.ScoreMultiTimeframeMin, 0m, 100m);
        if (options.VolumeConfirmRatio < 0.5m || options.VolumeConfirmRatio > 3m)
            errors.Add($"{nameof(options.VolumeConfirmRatio)} must be between 0.5 and 3 (current: {options.VolumeConfirmRatio}).");
        if (options.ZScoreMaxForEntry < 0.5m || options.ZScoreMaxForEntry > 5m)
            errors.Add($"{nameof(options.ZScoreMaxForEntry)} must be between 0.5 and 5 (current: {options.ZScoreMaxForEntry}).");
        if (options.ADXMinForAa < 10m || options.ADXMinForAa > 50m)
            errors.Add($"{nameof(options.ADXMinForAa)} must be between 10 and 50 (current: {options.ADXMinForAa}).");

        // FAZ 10 (F.3)
        if (options.DailyLossLimitUsdt <= 0 || options.DailyLossLimitUsdt > 100_000m)
            errors.Add($"{nameof(options.DailyLossLimitUsdt)} must be between 1 and 100000 (current: {options.DailyLossLimitUsdt}).");
        CheckRange(errors, nameof(options.DailyLossLimitPercentOfBalance), options.DailyLossLimitPercentOfBalance, 0.1m, 50m);
        if (options.nATRThresholdForReducedRisk < 1m || options.nATRThresholdForReducedRisk > 20m)
            errors.Add($"{nameof(options.nATRThresholdForReducedRisk)} must be between 1 and 20 (current: {options.nATRThresholdForReducedRisk}).");
        if (options.RiskPerTradeHighVolatilityUsdt <= 0 || options.RiskPerTradeHighVolatilityUsdt > options.RiskPerTradeUsdt)
            errors.Add($"{nameof(options.RiskPerTradeHighVolatilityUsdt)} must be > 0 and <= RiskPerTradeUsdt (current: {options.RiskPerTradeHighVolatilityUsdt}).");

        if (errors.Count > 0)
            return ValidateOptionsResult.Fail(errors);

        return ValidateOptionsResult.Success;
    }

    private static void CheckRange(List<string> errors, string name, decimal value, decimal min, decimal max)
    {
        if (value < min || value > max)
            errors.Add($"{name} must be between {min} and {max} (current: {value}).");
    }
}
