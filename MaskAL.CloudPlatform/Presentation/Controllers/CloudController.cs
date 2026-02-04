using MediatR;
using Microsoft.AspNetCore.Mvc;
using MaskAL.CloudPlatform.Application.Features.Simulations.Commands;
using MaskAL.CloudPlatform.Application.Features.Simulations.Queries;
using Microsoft.AspNetCore.SignalR;
using MaskAL.CloudPlatform.Infrastructure.Messaging;

namespace MaskAL.CloudPlatform.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CloudController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IHubContext<SystemStatusHub> _hubContext;

    public CloudController(IMediator mediator, IHubContext<SystemStatusHub> hubContext)
    {
        _mediator = mediator;
        _hubContext = hubContext;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSimulation(CreateSimulationCommand command)
    {
        var id = await _mediator.Send(command);
        
        // Notify clients via SignalR
        await _hubContext.Clients.All.SendAsync("ReceiveStatus", $"New simulation {command.Name} provisioning...");

        return Ok(new { SimulationId = id });
    }

    [HttpGet]
    public async Task<IActionResult> GetSimulations()
    {
        var result = await _mediator.Send(new GetSimulationsQuery());
        return Ok(result);
    }
}
