namespace MaskAL.EventPlatform.KafkaTopics.MarketEvents;

public static class MarketTopics
{
    // Fiyat değişiklikleri (Çok hızlı akar)
    public const string PriceTickerUpdates = "maskal.market.price.ticker";

    // Derinlik tablosu güncellemeleri
    public const string OrderBookSnapshot = "maskal.market.depth.snapshot";

    // Gerçekleşen işlemler
    public const string TradeExecuted = "maskal.market.trade.executed";
}