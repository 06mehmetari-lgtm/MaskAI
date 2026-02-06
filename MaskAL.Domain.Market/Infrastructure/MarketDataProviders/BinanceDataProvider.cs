using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using MaskAL.Domain.Market.Domain.PriceIngestion.ValueObjects;

namespace MaskAL.Domain.Market.Infrastructure.MarketDataProviders;

public class BinanceDataProvider : IMarketDataProvider
{
    public string ProviderName => "Binance";
    private const string WsUrl = "wss://stream.binance.com:9443/ws";

    public async IAsyncEnumerable<AssetPrice> GetLivePriceStreamAsync(string[] symbols, [EnumeratorCancellation] CancellationToken ct)
    {
        using var client = new ClientWebSocket();
        await client.ConnectAsync(new Uri(WsUrl), ct);

        // Örn: { "method": "SUBSCRIBE", "params": ["btcusdt@ticker"], "id": 1 }
        var subscribeMsg = JsonSerializer.Serialize(new { method = "SUBSCRIBE", @params = symbols.Select(s => $"{s.ToLower()}@ticker"), id = 1 });
        await client.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(subscribeMsg)), WebSocketMessageType.Text, true, ct);

        var buffer = new byte[1024 * 4];
        while (client.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            var result = await client.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
            var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("s", out var symbolProp))
            {
                var priceEvent = new AssetPrice
                {
                    Symbol = symbolProp.GetString()!,
                    Price = decimal.Parse(root.GetProperty("c").GetString()!, System.Globalization.CultureInfo.InvariantCulture),
                    Volume = decimal.Parse(root.GetProperty("v").GetString()!, System.Globalization.CultureInfo.InvariantCulture),
                    Exchange = ProviderName // ExchangeName değil Exchange
                };

                yield return priceEvent;
            }

        }
    }
}