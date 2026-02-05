using Microsoft.EntityFrameworkCore;
using MaskAL.CloudPlatform.Domain.Entities;
using MaskAL.CloudPlatform.Domain.Repositories;

namespace MaskAL.CloudPlatform.Infrastructure.Persistence.Repositories;

public class SimulationRepository : ISimulationRepository
{
    private readonly CloudDbContext _context;

    public SimulationRepository(CloudDbContext context)
    {
        _context = context;
    }

    public async Task<SimulationInstance?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Simulations.FindAsync(new object[] { id }, ct);
    }

    public async Task<List<SimulationInstance>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.Simulations.ToListAsync(ct);
    }

    public async Task AddAsync(SimulationInstance simulation, CancellationToken ct = default)
    {
        await _context.Simulations.AddAsync(simulation, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(SimulationInstance simulation, CancellationToken ct = default)
    {
        _context.Simulations.Update(simulation);
        await _context.SaveChangesAsync(ct);
    }
}
