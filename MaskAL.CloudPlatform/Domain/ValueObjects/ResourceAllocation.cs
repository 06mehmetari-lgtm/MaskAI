namespace MaskAL.CloudPlatform.Domain.ValueObjects;

public record ResourceAllocation(int CpuCores, int RamGB)
{
    public override string ToString() => $"{CpuCores} vCPU / {RamGB} GB RAM";
}
