using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace MaskAL.Experience.RealTimeWebSocketHub;

public class TradingHub : Hub
{
    // Context ve Groups artık 'Hub' sınıfından miras alındığı için tanınacak.
    public async Task JoinSymbolGroup(string symbol)
    {
        if (Context.User?.Identity?.IsAuthenticated == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, symbol);
        }
    }
}