using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.TaxEstimation.ValueObjects;

namespace MaskAL.Domain.Portfolio.Domain.TaxEstimation.Services;

/// <summary>
/// Vergi hesaplama servisi - Türkiye mevzuatına uygun.
/// </summary>
public interface ITaxCalculator
{
    TaxEstimate CalculateTax(TaxContext context);
}

public sealed record TaxContext
{
    public Guid UserId { get; init; }
    public int TaxYear { get; init; }
    public Money RealizedGains { get; init; }
    public Money RealizedLosses { get; init; }
    public IReadOnlyList<TaxableTrade> Trades { get; init; } = Array.Empty<TaxableTrade>();
}

public sealed record TaxableTrade
{
    public DateTime TradeDate { get; init; }
    public Currency Asset { get; init; }
    public Money Proceeds { get; init; }
    public Money CostBasis { get; init; }
    public bool IsShortTerm { get; init; } // < 1 yıl
}

/// <summary>
/// Default tax calculator - Türkiye vergi mevzuatı.
/// </summary>
public sealed class TurkeyTaxCalculator : ITaxCalculator
{
    // 2024 Türkiye vergi oranları
    private const decimal SHORT_TERM_RATE = 0.10m;  // %10 stopaj
    private const decimal LONG_TERM_RATE = 0.10m;   // %10 stopaj (1 yıldan uzun)
    private const decimal TAX_FREE_THRESHOLD = 0m;   // Muafiyet yok (kripto için)

    public TaxEstimate CalculateTax(TaxContext context)
    {
        var netGain = context.RealizedGains - context.RealizedLosses;

        if (!netGain.IsPositive)
        {
            return new TaxEstimate
            {
                UserId = context.UserId,
                TaxYear = context.TaxYear,
                GrossGains = context.RealizedGains,
                AllowableLosses = context.RealizedLosses,
                NetTaxableGain = Money.Zero(Currency.TRY),
                EstimatedTax = Money.Zero(Currency.TRY),
                EffectiveTaxRate = 0,
                CalculatedAtUtc = DateTime.UtcNow
            };
        }

        // Short-term vs long-term ayrımı
        var shortTermGains = context.Trades
            .Where(t => t.IsShortTerm && t.Proceeds > t.CostBasis)
            .Sum(t => (t.Proceeds - t.CostBasis).Amount);

        var longTermGains = context.Trades
            .Where(t => !t.IsShortTerm && t.Proceeds > t.CostBasis)
            .Sum(t => (t.Proceeds - t.CostBasis).Amount);

        var shortTermTax = shortTermGains * SHORT_TERM_RATE;
        var longTermTax = longTermGains * LONG_TERM_RATE;
        var totalTax = shortTermTax + longTermTax;

        return new TaxEstimate
        {
            UserId = context.UserId,
            TaxYear = context.TaxYear,
            GrossGains = context.RealizedGains,
            AllowableLosses = context.RealizedLosses,
            NetTaxableGain = netGain,
            ShortTermGains = Money.Of(shortTermGains, Currency.TRY),
            LongTermGains = Money.Of(longTermGains, Currency.TRY),
            ShortTermTax = Money.Of(shortTermTax, Currency.TRY),
            LongTermTax = Money.Of(longTermTax, Currency.TRY),
            EstimatedTax = Money.Of(totalTax, Currency.TRY),
            EffectiveTaxRate = netGain.Amount > 0 ? (totalTax / netGain.Amount) * 100 : 0,
            CalculatedAtUtc = DateTime.UtcNow
        };
    }
}
