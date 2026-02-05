using MediatR;

namespace MaskAL.CloudPlatform.Application.Features.Simulations.Commands;

public record CreateSimulationCommand(string Name, string Region, int Cpu, int Ram) : IRequest<Guid>;
