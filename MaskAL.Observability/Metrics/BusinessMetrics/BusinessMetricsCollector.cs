namespace MaskAL.Observability.Metrics.BusinessMetrics;

/// <summary>
/// İş metrikleri - Order execution, trade volume.
/// </summary>
public sealed class BusinessMetricsCollector
{
    private readonly IMetricCollector _collector;

    public BusinessMetricsCollector(IMetricCollector collector)
    {
        _collector = collector;
    }

    /// <summary>
    /// Order execution süresi.
    /// </summary>
    public IDisposable TrackOrderExecution(string orderType, string symbol)
    {
        return _collector.StartTimer("business_order_execution_ms", new Dictionary<string, string>
        {
            ["order_type"] = orderType,
            ["symbol"] = symbol
        });
    }

    /// <summary>
    /// Order sayısı.
    /// </summary>
    public void IncrementOrderCount(string orderType, string status)
    {
        _collector.IncrementCounter("business_orders_total", 1, new Dictionary<string, string>
        {
            ["order_type"] = orderType,
            ["status"] = status
        });
    }

    /// <summary>
    /// Trade volume.
    /// </summary>
    public void RecordTradeVolume(string symbol, decimal volume)
    {
        _collector.IncrementCounter("business_trade_volume", (double)volume, new Dictionary<string, string>
        {
            ["symbol"] = symbol
        });
    }

    /// <summary>
    /// Aktif kullanıcı sayısı.
    /// </summary>
    public void RecordActiveUsers(int count)
    {
        _collector.SetGauge("business_active_users", count, null);
    }

    /// <summary>
    /// API request count.
    /// </summary>
    public void IncrementApiRequest(string endpoint, int statusCode)
    {
        _collector.IncrementCounter("business_api_requests_total", 1, new Dictionary<string, string>
        {
            ["endpoint"] = endpoint,
            ["status_code"] = statusCode.ToString()
        });
    }

    /// <summary>
    /// Revenue tracking.
    /// </summary>
    public void RecordRevenue(decimal amount, string currency, string source)
    {
        _collector.IncrementCounter("business_revenue_total", (double)amount, new Dictionary<string, string>
        {
            ["currency"] = currency,
            ["source"] = source
        });
    }

    /// <summary>
    /// Wallet balance changes.
    /// </summary>
    public void RecordWalletTransaction(string transactionType, decimal amount, string currency)
    {
        _collector.IncrementCounter("business_wallet_transactions_total", 1, new Dictionary<string, string>
        {
            ["type"] = transactionType,
            ["currency"] = currency
        });
        _collector.IncrementCounter("business_wallet_volume", (double)amount, new Dictionary<string, string>
        {
            ["type"] = transactionType,
            ["currency"] = currency
        });
    }
}
