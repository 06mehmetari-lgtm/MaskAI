namespace MaskAL.Quality.LoadTesting.TradingBurstScenarios;
public class BurstLoadConfig {
    public int ConcurrentOrdersPerSecond => 10000;
    public int WebSocketConnectionSpike => 50000;
}
