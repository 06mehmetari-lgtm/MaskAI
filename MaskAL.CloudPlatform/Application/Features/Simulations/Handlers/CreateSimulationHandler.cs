using MediatR;
using MaskAL.CloudPlatform.Domain.Entities;
using MaskAL.CloudPlatform.Domain.Repositories;
using MaskAL.CloudPlatform.Domain.ValueObjects;

namespace MaskAL.CloudPlatform.Application.Features.Simulations.Handlers;

public class CreateSimulationHandler : IRequestHandler<Commands.CreateSimulationCommand, Guid>
{
    private readonly ISimulationRepository _repository;

    public CreateSimulationHandler(ISimulationRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> Handle(Commands.CreateSimulationCommand request, CancellationToken cancellationToken)
    {
        var resources = new ResourceAllocation(request.Cpu, request.Ram);
        var simulation = new SimulationInstance(request.Name, request.Region, resources);

        await _repository.AddAsync(simulation, cancellationToken);
        
        return simulation.Id;
    }
}
