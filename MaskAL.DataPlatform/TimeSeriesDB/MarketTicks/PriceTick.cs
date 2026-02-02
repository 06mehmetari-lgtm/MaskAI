namespace MaskAL.DataPlatform.TimeSeriesDB.MarketTicks;
public record PriceTick(string Symbol, decimal Bid, decimal Ask, DateTime Timestamp);
