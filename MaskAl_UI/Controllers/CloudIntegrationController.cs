using MediatR;
using Microsoft.AspNetCore.Mvc;
using MaskAL.CloudPlatform.Application.Features.Simulations.Commands;
using MaskAL.CloudPlatform.Application.Features.Simulations.Queries;

namespace MaskAl_UI.Controllers;

public class CloudIntegrationController : Controller
{
    private readonly IMediator _mediator;

    public CloudIntegrationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var simulations = await _mediator.Send(new GetSimulationsQuery());
        return View(simulations);
    }

    [HttpPost]
    public async Task<IActionResult> Provision(string name, string region, int cpu, int ram)
    {
        var command = new CreateSimulationCommand(name, region, cpu, ram);
        await _mediator.Send(command);
        
        // SignalR bildirimi zaten CloudController/Handler içinde yapılmalıydı ama
        // burada MediatR üzerinden gittiğimiz için Handler içinden veya HubContext inject edilerek gönderilebilir.
        // Şimdilik UI'da listeyi yenileyecek veya notification alacağız.
        
        return RedirectToAction("Index");
    }
}
