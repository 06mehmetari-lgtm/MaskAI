namespace MaskAL.CloudPlatform.MultiRegionFailover.ConsistencyRules;
public class RegionalFailoverPolicy {
    public string PrimaryRegion { get; set; } = "Europe-West";
    public string SecondaryRegion { get; set; } = "Europe-North";
    public bool AutoFailoverEnabled { get; set; } = true;
}
