namespace MaskAL.DataPlatform.CacheLayer.Redis;
public class MarketCache { public string KeyPrefix => "mkt:"; public TimeSpan Expiry => TimeSpan.FromSeconds(1); }
public class FeatureCache { public string KeyPrefix => "feat:"; public TimeSpan Expiry => TimeSpan.FromMinutes(5); }
