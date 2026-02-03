using MaskAL.Domain.Portfolio.Domain.Shared.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.PerformanceAnalytics.Services;
using MaskAL.Domain.Portfolio.Domain.PerformanceAnalytics.ValueObjects;
using MaskAL.Domain.Portfolio.Domain.TaxEstimation.Services;
using MaskAL.Domain.Portfolio.Domain.TaxEstimation.ValueObjects;

namespace MaskAL.Domain.Portfolio.Application.Reporting;

/// <summary>
/// Reporting use case - portföy raporlama.
/// </summary>
public sealed class ReportingUseCase
{
    private readonly IPerformanceMetrics _performanceMetrics;
    private readonly ITaxCalculator _taxCalculator;

    public ReportingUseCase(IPerformanceMetrics performanceMetrics, ITaxCalculator taxCalculator)
    {
        _performanceMetrics = performanceMetrics;
        _taxCalculator = taxCalculator;
    }

    public PortfolioReport GenerateReport(ReportRequest request)
    {
        var performance = _performanceMetrics.Calculate(request.UserId, request.PerformanceContext);

        var taxContext = new TaxContext
        {
            UserId = request.UserId,
            TaxYear = request.TaxYear,
            RealizedGains = request.RealizedGains,
            RealizedLosses = request.RealizedLosses,
            Trades = request.TaxableTrades
        };
        var taxEstimate = _taxCalculator.CalculateTax(taxContext);

        return new PortfolioReport
        {
            UserId = request.UserId,
            ReportDate = DateTime.UtcNow,
            PerformanceReport = performance,
            TaxEstimate = taxEstimate,
            ReportType = request.ReportType
        };
    }
}

public sealed record ReportRequest
{
    public Guid UserId { get; init; }
    public ReportType ReportType { get; init; }
    public int TaxYear { get; init; } = DateTime.UtcNow.Year;
    public PerformanceContext PerformanceContext { get; init; }
    public Money RealizedGains { get; init; }
    public Money RealizedLosses { get; init; }
    public IReadOnlyList<TaxableTrade> TaxableTrades { get; init; } = Array.Empty<TaxableTrade>();
}

public enum ReportType
{
    Monthly,
    Quarterly,
    Annual,
    TaxReport,
    Custom
}

public sealed record PortfolioReport
{
    public Guid UserId { get; init; }
    public DateTime ReportDate { get; init; }
    public ReportType ReportType { get; init; }
    public PerformanceReport PerformanceReport { get; init; }
    public TaxEstimate TaxEstimate { get; init; }
}
