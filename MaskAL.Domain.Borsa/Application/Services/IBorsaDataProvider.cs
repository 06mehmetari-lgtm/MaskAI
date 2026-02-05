using MaskAL.Domain.Borsa.Domain.Entities;
using MaskAL.Domain.Borsa.Domain.ValueObjects;

namespace MaskAL.Domain.Borsa.Application.Services;

public class ChartDataPoint
{
    public DateTime Date { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public long Volume { get; set; }
}

public interface IBorsaDataProvider
{
    Task<List<Hisse>> GetHisselerAsync();
    Task<Hisse?> GetHisseAsync(string sembol);
    Task<List<ChartDataPoint>> GetHistoryAsync(string sembol);
}
