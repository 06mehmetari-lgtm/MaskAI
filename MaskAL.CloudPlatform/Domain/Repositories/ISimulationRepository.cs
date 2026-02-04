using MaskAL.CloudPlatform.Domain.Entities;

namespace MaskAL.CloudPlatform.Domain.Repositories;

public interface ISimulationRepository
{
    Task<SimulationInstance?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<SimulationInstance>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(SimulationInstance simulation, CancellationToken ct = default);
    Task UpdateAsync(SimulationInstance simulation, CancellationToken ct = default);
}
