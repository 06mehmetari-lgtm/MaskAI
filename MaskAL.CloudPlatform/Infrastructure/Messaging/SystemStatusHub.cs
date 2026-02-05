using Microsoft.AspNetCore.SignalR;

namespace MaskAL.CloudPlatform.Infrastructure.Messaging;

public class SystemStatusHub : Hub
{
    public async Task SendStatusUpdate(string message)
    {
        await Clients.All.SendAsync("ReceiveStatus", message);
    }
}
