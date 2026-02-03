using System.Collections.Generic;

namespace MaskAL.CloudPlatform.MultiRegionFailover.ConsistencyRules;

public class RegionalFailoverPolicy
{
    public string PrimaryRegion { get; } = "Turkey-West (Istanbul)";
    public string SecondaryRegion { get; } = "Europe-Central (Frankfurt)";

    // Hangi durumlarda trafiği diğer ülkeye yönlendirelim?
    public List<string> FailoverTriggers { get; } = new List<string>
    {
        "DataCenterOutage",      // Veri merkezi komple gitti
        "LatencySpike_500ms",    // Gecikme 500ms'yi geçti
        "SecurityBreach_Level4"  // Çok büyük saldırı var, trafiği dağıt
    };

    // Failover (Geçiş) işlemi otomatik mi manuel mi olmalı?
    // Finansal verilerde veri kaybı riski varsa manuel onay gerekebilir.
    public bool RequiresManualApproval { get; set; } = true;

    // Veri tutarlılığı modu
    public string ConsistencyLevel => "StrongConsistency"; // Asla veri kaybetme, gerekirse yavaşla.
}