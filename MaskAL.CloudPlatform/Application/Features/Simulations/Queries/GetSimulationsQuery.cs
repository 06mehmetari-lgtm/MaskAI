using MediatR;
using MaskAL.CloudPlatform.Domain.Entities;
using MaskAL.CloudPlatform.Domain.Repositories;

namespace MaskAL.CloudPlatform.Application.Features.Simulations.Queries;

public record GetSimulationsQuery : IRequest<List<SimulationInstance>>;

public class GetSimulationsHandler : IRequestHandler<GetSimulationsQuery, List<SimulationInstance>>
{
    private readonly ISimulationRepository _repository;

    public GetSimulationsHandler(ISimulationRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<SimulationInstance>> Handle(GetSimulationsQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetAllAsync(cancellationToken);
    }
}
