using MaskAL.CloudPlatform.Domain.ValueObjects;

namespace MaskAL.CloudPlatform.Domain.Entities;

public class SimulationInstance
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string Region { get; private set; }
    public ResourceAllocation Resources { get; private set; }
    public SimulationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Ef Core
    private SimulationInstance() { }

    public SimulationInstance(string name, string region, ResourceAllocation resources)
    {
        Id = Guid.NewGuid();
        Name = name;
        Region = region;
        Resources = resources;
        Status = SimulationStatus.Provisioning;
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkAsRunning()
    {
        if (Status == SimulationStatus.Provisioning)
            Status = SimulationStatus.Running;
    }

    public void Stop()
    {
        Status = SimulationStatus.Stopped;
    }
}

public enum SimulationStatus
{
    Provisioning,
    Running,
    Stopped,
    Failed
}
