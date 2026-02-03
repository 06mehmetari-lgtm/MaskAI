using MaskAL.Domain.Trading.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Trading.Domain.SlippageControl.Services;

/// <summary>
/// Slippage calculator - fiyat kayması hesaplama.
/// </summary>
public interface ISlippageCalculator
{
    SlippageResult Calculate(Price expectedPrice, Price actualPrice);
    bool IsSlippageAcceptable(Price expectedPrice, Price actualPrice, decimal maxSlippagePercent);
}

/// <summary>
/// Slippage sonucu.
/// </summary>
public sealed record SlippageResult
{
    public Price ExpectedPrice { get; init; }
    public Price ActualPrice { get; init; }
    public decimal SlippageAmount { get; init; }
    public decimal SlippagePercent { get; init; }
    public SlippageDirection Direction { get; init; }

    public bool IsPositive => Direction == SlippageDirection.Favorable;
    public bool IsNegative => Direction == SlippageDirection.Unfavorable;
}

public enum SlippageDirection
{
    None = 0,
    Favorable = 1,    // Beklentiden iyi
    Unfavorable = 2   // Beklentiden kötü
}

/// <summary>
/// Default slippage calculator.
/// </summary>
public sealed class SlippageCalculator : ISlippageCalculator
{
    public SlippageResult Calculate(Price expectedPrice, Price actualPrice)
    {
        var slippageAmount = actualPrice.Value - expectedPrice.Value;
        var slippagePercent = expectedPrice.Value != 0
            ? (slippageAmount / expectedPrice.Value) * 100
            : 0;

        var direction = slippageAmount switch
        {
            0 => SlippageDirection.None,
            > 0 => SlippageDirection.Unfavorable, // Buy için kötü
            _ => SlippageDirection.Favorable       // Buy için iyi
        };

        return new SlippageResult
        {
            ExpectedPrice = expectedPrice,
            ActualPrice = actualPrice,
            SlippageAmount = slippageAmount,
            SlippagePercent = Math.Abs(slippagePercent),
            Direction = direction
        };
    }

    public bool IsSlippageAcceptable(Price expectedPrice, Price actualPrice, decimal maxSlippagePercent)
    {
        var result = Calculate(expectedPrice, actualPrice);
        return result.SlippagePercent <= maxSlippagePercent;
    }
}
