using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.TaxEstimation.ValueObjects;

/// <summary>
/// Vergi tahmini.
/// </summary>
public sealed record TaxEstimate
{
    public Guid UserId { get; init; }
    public int TaxYear { get; init; }

    // Gains/Losses
    public Money GrossGains { get; init; }
    public Money AllowableLosses { get; init; }
    public Money NetTaxableGain { get; init; }

    // Term breakdown
    public Money ShortTermGains { get; init; }
    public Money LongTermGains { get; init; }
    public Money ShortTermTax { get; init; }
    public Money LongTermTax { get; init; }

    // Total
    public Money EstimatedTax { get; init; }
    public decimal EffectiveTaxRate { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    // Disclaimer
    public string Disclaimer => "Bu tahmin bilgilendirme amaçlıdır. Kesin vergi hesaplaması için mali müşavirinize danışın.";
}

/// <summary>
/// Vergi optimizasyon önerisi.
/// </summary>
public sealed record TaxOptimizationSuggestion
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public Money PotentialSavings { get; init; }
    public TaxStrategy Strategy { get; init; }
}

public enum TaxStrategy
{
    TaxLossHarvesting,    // Zarar gerçekleştirerek kazançları offset'le
    HoldLonger,           // 1 yıl bekle
    DeferGains,           // Kazancı erken al
    GiftingStrategy       // Hediye et
}
