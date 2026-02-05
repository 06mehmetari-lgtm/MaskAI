using Microsoft.AspNetCore.SignalR;

namespace MaskAL.CloudPlatform.Infrastructure.Messaging;

/// <summary>
/// Kripto verilerini ve AI sinyallerini anlık (streaming) olarak istemcilere ulaştıran kanal.
/// </summary>
public class TradingHub : Hub
{
    // İleride kullanıcıya özel odalar (Rooms) eklenebilir.
}
