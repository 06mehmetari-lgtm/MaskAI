using System.Linq;
using Microsoft.Extensions.Options;

namespace MaskAl_UI.Options;

/// <summary>
/// Global institutional-grade validation engine for TradingBot configuration.
/// Enforces AI-grade risk protection, hard guardrails, and safe defaults.
/// TradingBot appsettings doğrulaması — hatalı değerler uygulama başlarken tespit edilir (Faz 2, 7, 9, 10).
/// </summary>
public sealed class TradingBotOptionsValidator : IValidateOptions<TradingBotOptions>
{
    private const int ScanIntervalSecMin = 5;
    private const int ScanIntervalSecMax = 3600;
    private const int ExecutionIntervalSecMin = 1;
    private const int ExecutionIntervalSecMax = 300;
    private const decimal RiskPerTradePctMax = 10m;
    private const decimal MaxDailyLossPctMax = 50m;
    private const decimal MaxDrawdownPctMax = 50m;
    private const decimal MaxPortfolioRiskPctMax = 100m;
    private const decimal DefaultStopLossPctMax = 20m;
    private const decimal DefaultTakeProfitPctMax = 100m;
    private const decimal MaxSpreadPctMax = 10m;
    private const int MaxSignalsPerMinuteMax = 120;
    private const int LadderCountMin = 1;
    private const int LadderCountMax = 5;
    private const decimal LadderAllocationSumTolerance = 0.01m;

    public ValidateOptionsResult Validate(string? name, TradingBotOptions options)
    {
        if (options == null)
            return ValidateOptionsResult.Fail("TradingBot options null.");

        var errors = new List<string>();

        ValidateEngineSafety(options, errors);
        ValidateRiskManagement(options, errors);
        ValidatePortfolioLimits(options, errors);
        ValidateSlTpAndTrailing(options, errors);
        ValidateLadderedOte(options, errors);
        ValidateLiquidityAndSpread(options, errors);
        ValidateCooldownsAndAntiSpam(options, errors);
        ValidateAiScoring(options, errors);
        ValidateLoggingAndDiagnostics(options, errors);
        ValidateBackground(options, errors);
        ValidateScanOptions(options, errors);

        if (errors.Count > 0)
            return ValidateOptionsResult.Fail(errors);

        return ValidateOptionsResult.Success;
    }

    #region 1) Engine Safety

    private static void ValidateEngineSafety(TradingBotOptions options, List<string> errors)
    {
        if (options.ScanIntervalSeconds < ScanIntervalSecMin || options.ScanIntervalSeconds > ScanIntervalSecMax)
            errors.Add($"{nameof(options.ScanIntervalSeconds)} must be between {ScanIntervalSecMin} and {ScanIntervalSecMax} (current: {options.ScanIntervalSeconds}).");
        if (options.ExecutionIntervalSeconds < ExecutionIntervalSecMin || options.ExecutionIntervalSeconds > ExecutionIntervalSecMax)
            errors.Add($"{nameof(options.ExecutionIntervalSeconds)} must be between {ExecutionIntervalSecMin} and {ExecutionIntervalSecMax} (current: {options.ExecutionIntervalSeconds}).");
        if (string.IsNullOrWhiteSpace(options.Mode))
            errors.Add($"{nameof(options.Mode)} must be set (e.g. Classic or Quantum).");
    }

    #endregion

    #region 2) Risk Management Protection

    private void ValidateRiskManagement(TradingBotOptions options, List<string> errors)
    {
        if (options.RiskPerTradeUsdt <= 0)
            errors.Add($"{nameof(options.RiskPerTradeUsdt)} must be > 0 (current: {options.RiskPerTradeUsdt}).");

        if (options.RiskPerTradePct < 0m || options.RiskPerTradePct > RiskPerTradePctMax)
            errors.Add($"{nameof(options.RiskPerTradePct)} must be between 0 and {RiskPerTradePctMax} (current: {options.RiskPerTradePct}).");
        if (options.MaxDailyLossPct < 0m || options.MaxDailyLossPct > MaxDailyLossPctMax)
            errors.Add($"{nameof(options.MaxDailyLossPct)} must be between 0 and {MaxDailyLossPctMax} (current: {options.MaxDailyLossPct}).");
        if (options.MaxDrawdownPct < 0m || options.MaxDrawdownPct > MaxDrawdownPctMax)
            errors.Add($"{nameof(options.MaxDrawdownPct)} must be between 0 and {MaxDrawdownPctMax} (current: {options.MaxDrawdownPct}).");
        if (options.MaxPortfolioRiskPct < 0m || options.MaxPortfolioRiskPct > MaxPortfolioRiskPctMax)
            errors.Add($"{nameof(options.MaxPortfolioRiskPct)} must be between 0 and {MaxPortfolioRiskPctMax} (current: {options.MaxPortfolioRiskPct}).");

        if (options.DailyLossLimitUsdt <= 0 || options.DailyLossLimitUsdt > 100_000m)
            errors.Add($"{nameof(options.DailyLossLimitUsdt)} must be between 1 and 100000 (current: {options.DailyLossLimitUsdt}).");
        CheckRange(errors, nameof(options.DailyLossLimitPercentOfBalance), options.DailyLossLimitPercentOfBalance, 0.1m, 50m);
        if (options.nATRThresholdForReducedRisk < 1m || options.nATRThresholdForReducedRisk > 20m)
            errors.Add($"{nameof(options.nATRThresholdForReducedRisk)} must be between 1 and 20 (current: {options.nATRThresholdForReducedRisk}).");
        if (options.RiskPerTradeHighVolatilityUsdt <= 0 || options.RiskPerTradeHighVolatilityUsdt > options.RiskPerTradeUsdt)
            errors.Add($"{nameof(options.RiskPerTradeHighVolatilityUsdt)} must be > 0 and <= RiskPerTradeUsdt (current: {options.RiskPerTradeHighVolatilityUsdt}).");
    }

    #endregion

    #region 3) Portfolio Limits

    private static void ValidatePortfolioLimits(TradingBotOptions options, List<string> errors)
    {
        if (options.MaxOpenPositions < 1 || options.MaxOpenPositions > 100)
            errors.Add($"{nameof(options.MaxOpenPositions)} must be between 1 and 100 (current: {options.MaxOpenPositions}).");
        if (options.InitialBalance < 0m)
            errors.Add($"{nameof(options.InitialBalance)} must be >= 0 (current: {options.InitialBalance}).");
        if (options.MaxAllocationPerCoinPct < 1m || options.MaxAllocationPerCoinPct > 100m)
            errors.Add($"{nameof(options.MaxAllocationPerCoinPct)} must be between 1 and 100 (current: {options.MaxAllocationPerCoinPct}).");
        if (options.MaxPositionSizeUsdt <= 0)
            errors.Add($"{nameof(options.MaxPositionSizeUsdt)} must be > 0 (current: {options.MaxPositionSizeUsdt}).");
        if (options.MinOrderUsd < 0m)
            errors.Add($"{nameof(options.MinOrderUsd)} must be >= 0 (current: {options.MinOrderUsd}).");
        if (options.MaxOrderUsd < 0m)
            errors.Add($"{nameof(options.MaxOrderUsd)} must be >= 0 (current: {options.MaxOrderUsd}).");
        if (options.MinOrderUsd > options.MaxOrderUsd)
            errors.Add($"{nameof(options.MinOrderUsd)} must be <= {nameof(options.MaxOrderUsd)} (current: {options.MinOrderUsd} vs {options.MaxOrderUsd}).");
    }

    #endregion

    #region 4) SL/TP + Trailing Validation

    private static void ValidateSlTpAndTrailing(TradingBotOptions options, List<string> errors)
    {
        if (options.DefaultStopLossPct < 0m || options.DefaultStopLossPct > DefaultStopLossPctMax)
            errors.Add($"{nameof(options.DefaultStopLossPct)} must be between 0 and {DefaultStopLossPctMax} (current: {options.DefaultStopLossPct}).");
        if (options.DefaultTakeProfitPct < 0m || options.DefaultTakeProfitPct > DefaultTakeProfitPctMax)
            errors.Add($"{nameof(options.DefaultTakeProfitPct)} must be between 0 and {DefaultTakeProfitPctMax} (current: {options.DefaultTakeProfitPct}).");

        CheckRange(errors, nameof(options.K1Min), options.K1Min, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.K1LowVol), options.K1LowVol, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.K1Normal), options.K1Normal, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.K1HighVol), options.K1HighVol, 1.0m, 4.0m);
        CheckRange(errors, nameof(options.MinRewardRiskRatio), options.MinRewardRiskRatio, 1.0m, 4.0m);

        CheckRange(errors, nameof(options.TrailingActivationPercent), options.TrailingActivationPercent, 0m, 100m);
        CheckRange(errors, nameof(options.TrailingPercentBelowPeak), options.TrailingPercentBelowPeak, 0.1m, 10m);
        if (options.TrailingActivationPct < 0m || options.TrailingActivationPct > 100m)
            errors.Add($"{nameof(options.TrailingActivationPct)} must be between 0 and 100 (current: {options.TrailingActivationPct}).");
        if (options.TrailingDistancePct < 0m || options.TrailingDistancePct > 10m)
            errors.Add($"{nameof(options.TrailingDistancePct)} must be between 0 and 10 (current: {options.TrailingDistancePct}).");
        if (options.TrailingStepPct < 0m || options.TrailingStepPct > 5m)
            errors.Add($"{nameof(options.TrailingStepPct)} must be between 0 and 5 (current: {options.TrailingStepPct}).");
    }

    #endregion

    #region 5) Laddered OTE Validation

    private void ValidateLadderedOte(TradingBotOptions options, List<string> errors)
    {
        if (options.LadderStage2AtrMult < 0 || options.LadderStage3AtrMult < 0)
            errors.Add("Ladder ATR multipliers must be >= 0.");
        if (options.LadderStage3AtrMult < options.LadderStage2AtrMult)
            errors.Add("LadderStage3AtrMult should be >= LadderStage2AtrMult (deeper discount for stage 3).");

        if (options.LadderCount < LadderCountMin || options.LadderCount > LadderCountMax)
            errors.Add($"{nameof(options.LadderCount)} must be between {LadderCountMin} and {LadderCountMax} (current: {options.LadderCount}).");

        if (!string.IsNullOrWhiteSpace(options.LadderAllocationPercents))
        {
            var parts = options.LadderAllocationPercents.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length > 0)
            {
                decimal sum = 0m;
                foreach (var p in parts)
                {
                    if (!decimal.TryParse(p, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var val) || val < 0m || val > 100m)
                    {
                        errors.Add($"{nameof(options.LadderAllocationPercents)} must be comma-separated numbers 0-100 (current: {options.LadderAllocationPercents}).");
                        break;
                    }
                    sum += val;
                }
                if (errors.All(e => !e.Contains(nameof(options.LadderAllocationPercents))))
                {
                    if (Math.Abs(sum - 100m) > LadderAllocationSumTolerance)
                        errors.Add($"{nameof(options.LadderAllocationPercents)} must sum to 100 (current sum: {sum}).");
                }
            }
        }

        if (options.EnableLaddering && options.MinOrderUsd > 0 && options.MinOrderUsd < 1m)
            errors.Add($"When laddering is enabled, {nameof(options.MinOrderUsd)} must be >= 1 for safe execution (current: {options.MinOrderUsd}).");
    }

    #endregion

    #region 6) Liquidity & Spread Filters

    private static void ValidateLiquidityAndSpread(TradingBotOptions options, List<string> errors)
    {
        if (options.MinVolume24hUsd < 0m)
            errors.Add($"{nameof(options.MinVolume24hUsd)} must be >= 0 (current: {options.MinVolume24hUsd}).");
        if (options.MaxSpreadPct <= 0m || options.MaxSpreadPct > MaxSpreadPctMax)
            errors.Add($"{nameof(options.MaxSpreadPct)} must be between 0 and {MaxSpreadPctMax} (current: {options.MaxSpreadPct}).");
        if (options.MinOrderBookDepthUsd < 0m)
            errors.Add($"{nameof(options.MinOrderBookDepthUsd)} must be >= 0 (current: {options.MinOrderBookDepthUsd}).");
    }

    #endregion

    #region 7) Anti-Spam / Cooldowns

    private static void ValidateCooldownsAndAntiSpam(TradingBotOptions options, List<string> errors)
    {
        if (options.CoolingOffMinutes < 0 || options.CoolingOffMinutes > 1440)
            errors.Add($"{nameof(options.CoolingOffMinutes)} must be between 0 and 1440 (current: {options.CoolingOffMinutes}).");
        if (options.CooldownAfterBuySeconds < 0)
            errors.Add($"{nameof(options.CooldownAfterBuySeconds)} must be >= 0 (current: {options.CooldownAfterBuySeconds}).");
        if (options.CooldownAfterSellSeconds < 0)
            errors.Add($"{nameof(options.CooldownAfterSellSeconds)} must be >= 0 (current: {options.CooldownAfterSellSeconds}).");
        if (options.MaxSignalsPerMinute < 1 || options.MaxSignalsPerMinute > MaxSignalsPerMinuteMax)
            errors.Add($"{nameof(options.MaxSignalsPerMinute)} must be between 1 and {MaxSignalsPerMinuteMax} (current: {options.MaxSignalsPerMinute}).");
    }

    #endregion

    #region 8) AI Scoring / Institutional Filters

    private static void ValidateAiScoring(TradingBotOptions options, List<string> errors)
    {
        CheckRange(errors, nameof(options.MinScoreAaa), options.MinScoreAaa, 0m, 100m);
        CheckRange(errors, nameof(options.MinScoreAa), options.MinScoreAa, 0m, 100m);
        CheckRange(errors, nameof(options.MinScoreA), options.MinScoreA, 0m, 100m);
        CheckRange(errors, nameof(options.MinScoreB), options.MinScoreB, 0m, 100m);
        CheckRange(errors, nameof(options.MinR2Aaa), options.MinR2Aaa, 0m, 1m);
        CheckRange(errors, nameof(options.MinR2Aa), options.MinR2Aa, 0m, 1m);
        CheckRange(errors, nameof(options.MinR2A), options.MinR2A, 0m, 1m);

        if (options.MinScoreToBuy < 0m || options.MinScoreToBuy > 100m)
            errors.Add($"{nameof(options.MinScoreToBuy)} must be between 0 and 100 (current: {options.MinScoreToBuy}).");
        if (options.MinConfidenceToExecute < 0m || options.MinConfidenceToExecute > 1m)
            errors.Add($"{nameof(options.MinConfidenceToExecute)} must be between 0 and 1 (current: {options.MinConfidenceToExecute}).");

        CheckRange(errors, nameof(options.ScoreMultiTimeframeMin), options.ScoreMultiTimeframeMin, 0m, 100m);
        if (options.VolumeConfirmRatio < 0.5m || options.VolumeConfirmRatio > 3m)
            errors.Add($"{nameof(options.VolumeConfirmRatio)} must be between 0.5 and 3 (current: {options.VolumeConfirmRatio}).");
        if (options.ZScoreMaxForEntry < 0.5m || options.ZScoreMaxForEntry > 5m)
            errors.Add($"{nameof(options.ZScoreMaxForEntry)} must be between 0.5 and 5 (current: {options.ZScoreMaxForEntry}).");
        if (options.ADXMinForAa < 10m || options.ADXMinForAa > 50m)
            errors.Add($"{nameof(options.ADXMinForAa)} must be between 10 and 50 (current: {options.ADXMinForAa}).");
    }

    #endregion

    #region 9) Logging & Diagnostics

    private static void ValidateLoggingAndDiagnostics(TradingBotOptions options, List<string> errors)
    {
        if (options.DiagnosticsLevel < 0 || options.DiagnosticsLevel > 3)
            errors.Add($"{nameof(options.DiagnosticsLevel)} must be between 0 and 3 (current: {options.DiagnosticsLevel}).");
    }

    #endregion

    #region 10) Background (FAZ 7)

    private static void ValidateBackground(TradingBotOptions options, List<string> errors)
    {
        if (options.BackgroundRiskIntervalSec < 5 || options.BackgroundRiskIntervalSec > 300)
            errors.Add($"{nameof(options.BackgroundRiskIntervalSec)} must be between 5 and 300 (current: {options.BackgroundRiskIntervalSec}).");
        if (string.IsNullOrWhiteSpace(options.BackgroundUserId))
            errors.Add($"{nameof(options.BackgroundUserId)} must be set for background risk/ladder processing.");
        if (options.BackgroundInitialDelaySec < 0 || options.BackgroundInitialDelaySec > 120)
            errors.Add($"{nameof(options.BackgroundInitialDelaySec)} must be between 0 and 120 (current: {options.BackgroundInitialDelaySec}).");
    }

    private static void ValidateScanOptions(TradingBotOptions options, List<string> errors)
    {
        if (options.ScanMaxDegreeOfParallelism < 0 || options.ScanMaxDegreeOfParallelism > 100)
            errors.Add($"{nameof(options.ScanMaxDegreeOfParallelism)} must be between 0 and 100 (0=default 45, current: {options.ScanMaxDegreeOfParallelism}).");
        if (options.ScanTopN < 0)
            errors.Add($"{nameof(options.ScanTopN)} must be >= 0 (0=all coins, current: {options.ScanTopN}).");
        if (options.ScanPortfolioParallelism < 0 || options.ScanPortfolioParallelism > 100)
            errors.Add($"{nameof(options.ScanPortfolioParallelism)} must be between 0 and 100 (0=default 28, current: {options.ScanPortfolioParallelism}).");
        if (options.RateLimitBackoffSeconds < 0)
            errors.Add($"{nameof(options.RateLimitBackoffSeconds)} must be >= 0.");
        if (options.RateLimitBackoffMaxSeconds < 1 || options.RateLimitBackoffMaxSeconds > 300)
            errors.Add($"{nameof(options.RateLimitBackoffMaxSeconds)} must be between 1 and 300 (current: {options.RateLimitBackoffMaxSeconds}).");
    }

    #endregion

    private static void CheckRange(List<string> errors, string name, decimal value, decimal min, decimal max)
    {
        if (value < min || value > max)
            errors.Add($"{name} must be between {min} and {max} (current: {value}).");
    }
}
