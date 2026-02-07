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

        // Arka plan aralığı
        if (options.BackgroundRiskIntervalSec < 5 || options.BackgroundRiskIntervalSec > 300)
            errors.Add($"{nameof(options.BackgroundRiskIntervalSec)} must be between 5 and 300 (current: {options.BackgroundRiskIntervalSec}).");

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
