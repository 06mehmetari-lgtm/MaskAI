using Microsoft.AspNetCore.SignalR;
using MaskAL.Domain.Borsa.Application.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MaskAL.Domain.Borsa.Infrastructure.Hubs;

public class BorsaHub : Hub
{
    public async Task JoinBorsaGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "BorsaUsers");
    }

    public async Task LeaveBorsaGroup()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "BorsaUsers");
    }
}

public class BorsaUpdateService : IHostedService, IDisposable
{
    private readonly IHubContext<BorsaHub> _hubContext;
    private readonly IServiceProvider _serviceProvider;
    private Timer? _timer;

    public BorsaUpdateService(IHubContext<BorsaHub> hubContext, IServiceProvider serviceProvider)
    {
        _hubContext = hubContext;
        _serviceProvider = serviceProvider;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Update every 30 seconds (Yahoo Finance data refreshes every 15 min, but we check frequently)
        _timer = new Timer(BroadcastBorsaUpdate, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        return Task.CompletedTask;
    }

    private async void BroadcastBorsaUpdate(object? state)
    {
        using var scope = _serviceProvider.CreateScope();
        var borsaProvider = scope.ServiceProvider.GetRequiredService<IBorsaDataProvider>();

        try
        {
            var hisseler = await borsaProvider.GetHisselerAsync();
            await _hubContext.Clients.Group("BorsaUsers").SendAsync("ReceiveBorsaUpdate", hisseler);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BorsaUpdateService] Error: {ex.Message}");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
