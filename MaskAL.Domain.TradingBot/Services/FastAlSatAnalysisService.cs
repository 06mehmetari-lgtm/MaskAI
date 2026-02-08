using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MaskAL.Domain.TradingBot.Interfaces;
using MaskAL.Domain.TradingBot.Models;

namespace MaskAL.Domain.TradingBot.Services;

/// <summary>
/// Hızlı AlSat: 30 dakika içinde yükselme/düşme tahmini.
/// Binance spot (klines, order book, son işlemler, 24h ticker) + kaldıraç (funding rate, open interest) verilerini kullanır.
/// Hangi verilere baktığımız detay sayfasında açıkça listelenir.
/// </summary>
public class FastAlSatAnalysisService
{
    private readonly IBinanceRestClient _client;

    public FastAlSatAnalysisService(IBinanceRestClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <summary>
    /// Tek sembol için 30 dakika analizi. Tüm veri kaynakları paralel çekilir; bakılan her kaynak dataSourcesUsed ve detailedRationale içinde yazılır.
    /// </summary>
    public async Task<FastAlSatResult?> AnalyzeAsync(string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol)) return null;
        symbol = symbol.Trim().ToUpperInvariant();

        var dataSourcesUsed = new List<string>();
        var rationaleParts = new List<string>();

        // Paralel veri çekimi
        var klines5mTask = _client.GetKlinesAsync(symbol, "5m", 6);
        var klines1mTask = _client.GetKlinesAsync(symbol, "1m", 30);
        var orderBookTask = _client.GetOrderBookAsync(symbol, 50);
        var recentTradesTask = _client.GetRecentTradesAsync(symbol, 100);
        var ticker24hTask = _client.Get24hTickerAsync(symbol);

        Task<decimal> fundingTask = SafeGetFundingRateAsync(symbol);
        Task<decimal> openInterestTask = SafeGetOpenInterestAsync(symbol);

        await Task.WhenAll(klines5mTask, klines1mTask, orderBookTask, recentTradesTask, ticker24hTask, fundingTask, openInterestTask).ConfigureAwait(false);

        var klines5m = await klines5mTask.ConfigureAwait(false);
        var klines1m = await klines1mTask.ConfigureAwait(false);
        var orderBook = await orderBookTask.ConfigureAwait(false);
        var recentTrades = await recentTradesTask.ConfigureAwait(false);
        var ticker24h = await ticker24hTask.ConfigureAwait(false);
        var fundingRatePct = await fundingTask.ConfigureAwait(false);
        var openInterest = await openInterestTask.ConfigureAwait(false);

        decimal currentPrice = ticker24h?.LastPrice ?? 0;
        if (currentPrice <= 0 && orderBook.Bids.Count > 0) currentPrice = orderBook.Bids[0].Price;
        if (currentPrice <= 0 && orderBook.Asks.Count > 0) currentPrice = orderBook.Asks[0].Price;
        if (currentPrice <= 0 && klines5m.Count > 0) currentPrice = klines5m[klines5m.Count - 1].Close;
        if (currentPrice <= 0) return null;

        // ---- Veri kaynakları listesi (detay sayfasında gösterilecek) ----
        dataSourcesUsed.Add("Spot 5 dakikalık mumlar (son 6 mum = 30 dakika)");
        dataSourcesUsed.Add("Spot 1 dakikalık mumlar (son 30 mum = 30 dakika)");
        dataSourcesUsed.Add("Spot emir defteri (order book) — 50 seviye alış/satış derinliği");
        dataSourcesUsed.Add("Spot son 100 işlem — alıcı/satıcı hacim oranı (emir akışı)");
        dataSourcesUsed.Add("Spot 24 saatlik ticker — fiyat, hacim, değişim %");
        if (fundingRatePct != 0) dataSourcesUsed.Add($"Kaldıraç (Futures) funding rate — son oran %{fundingRatePct:F4}");
        if (openInterest > 0) dataSourcesUsed.Add($"Kaldıraç (Futures) açık pozisyon (open interest) — {openInterest:N0} kontrat");

        // ---- 1) 5m momentum (son 30 dk fiyat yönü) ----
        decimal momentum5mPct = 0;
        if (klines5m.Count >= 2 && klines5m[0].Open > 0)
        {
            momentum5mPct = (klines5m[klines5m.Count - 1].Close - klines5m[0].Open) / klines5m[0].Open * 100m;
            rationaleParts.Add($"5m momentum (30dk): %{momentum5mPct:F2}");
        }

        // ---- 2) 1m momentum (son 30 dk daha granüler) ----
        decimal momentum1mPct = 0;
        if (klines1m.Count >= 2 && klines1m[0].Open > 0)
        {
            momentum1mPct = (klines1m[klines1m.Count - 1].Close - klines1m[0].Open) / klines1m[0].Open * 100m;
            rationaleParts.Add($"1m momentum (30dk): %{momentum1mPct:F2}");
        }

        // ---- 3) Volatilite (5m mum aralıkları ortalaması) ----
        decimal volatilityPct = 0;
        if (klines5m.Count > 0)
        {
            var ranges = klines5m.Where(k => k.Open > 0).Select(k => (k.High - k.Low) / k.Open * 100m).ToList();
            volatilityPct = ranges.Count > 0 ? ranges.Average() : 0.15m;
            rationaleParts.Add($"5m volatilite (ortalama mum aralığı): %{volatilityPct:F2}");
        }
        if (volatilityPct < 0.01m) volatilityPct = 0.15m;

        // ---- 4) Order book dengesi (emir defteri alış/satış baskısı) ----
        decimal obImbalance = 1m;
        decimal obPressure = 0m;
        if (orderBook.Bids.Any() && orderBook.Asks.Any())
        {
            var metrics = OrderBookAnalyticsService.Compute(orderBook, currentPrice);
            obImbalance = metrics.Imbalance;
            obPressure = metrics.Pressure;
            dataSourcesUsed.Add($"Emir defteri metrikleri — dengesizlik: {obImbalance:F2}, baskı: {obPressure:F2}");
            rationaleParts.Add($"Order book dengesi: {obImbalance:F2} (>1 alım baskısı, <1 satım baskısı)");
        }

        // ---- 5) Son işlemlerden emir akışı (kaç alış / kaç satış) ----
        decimal buyVolume = 0, sellVolume = 0;
        if (recentTrades != null && recentTrades.Count > 0)
        {
            foreach (var t in recentTrades)
            {
                var q = t.Price * t.Quantity;
                if (t.IsBuyerMaker) sellVolume += q; else buyVolume += q;
            }
            var totalFlow = buyVolume + sellVolume;
            var buyRatio = totalFlow > 0 ? buyVolume / totalFlow : 0.5m;
            rationaleParts.Add($"Son 100 işlem alış/satış (USDT): alış %{(buyRatio * 100):F0}, satış %{((1 - buyRatio) * 100):F0}");
            dataSourcesUsed.Add($"Son işlemler — alış hacmi: {buyVolume:N0} USDT, satış hacmi: {sellVolume:N0} USDT");
        }

        // ---- 6) 24h ticker (hacim, değişim) ----
        decimal change24hPct = ticker24h?.PriceChangePercent ?? 0;
        decimal quoteVolume24h = ticker24h?.QuoteVolume ?? 0;
        rationaleParts.Add($"24s değişim: %{change24hPct:F2}, 24s hacim (USDT): {quoteVolume24h:N0}");

        // ---- 7) Funding rate etkisi (pozitif = long baskısı, negatif = short baskısı) ----
        if (fundingRatePct != 0)
            rationaleParts.Add($"Kaldıraç funding rate: %{fundingRatePct:F4} (pozitif = long baskısı)");

        // ---- 8) Tahmini hareket yüzdesi (volatilite + momentum yönü) ----
        decimal expectedUpPct = Math.Round(volatilityPct * 0.6m, 4);
        decimal expectedDownPct = Math.Round(volatilityPct * 0.6m, 4);
        var momentumBlend = (momentum5mPct + momentum1mPct) / 2m;
        if (momentumBlend < 0)
        {
            expectedDownPct = Math.Round(Math.Min(volatilityPct * 1.2m, Math.Abs(momentumBlend) + volatilityPct * 0.3m), 4);
            expectedUpPct = Math.Round(volatilityPct * 0.4m, 4);
        }
        else if (momentumBlend > 0)
        {
            expectedUpPct = Math.Round(Math.Min(volatilityPct * 1.2m, momentumBlend + volatilityPct * 0.3m), 4);
            expectedDownPct = Math.Round(volatilityPct * 0.4m, 4);
        }

        // ---- 9) Olasılık (order book + momentum + işlem akışı) ----
        decimal baseProb = 50m;
        if (obImbalance > 1.1m) baseProb = 55m + Math.Min(15m, (obImbalance - 1.1m) * 50m);
        else if (obImbalance < 0.9m) baseProb = 45m - Math.Min(15m, (0.9m - obImbalance) * 50m);
        baseProb += momentumBlend * 0.5m;
        if (recentTrades != null && recentTrades.Count > 0)
        {
            var totalFlow = buyVolume + sellVolume;
            var buyRatio = totalFlow > 0 ? buyVolume / totalFlow : 0.5m;
            baseProb += (buyRatio - 0.5m) * 20m;
        }
        if (fundingRatePct > 0) baseProb += Math.Min(5m, fundingRatePct * 100m);
        if (fundingRatePct < 0) baseProb -= Math.Min(5m, Math.Abs(fundingRatePct) * 100m);
        decimal probUp30m = Math.Round(Math.Clamp(baseProb, 20m, 80m), 2);
        decimal probDown30m = Math.Round(100m - probUp30m, 2);

        // ---- 10) Derece (A/B/C) ----
        string rating = "C";
        if (volatilityPct >= 0.5m && (expectedUpPct >= 0.3m || expectedDownPct >= 0.3m)) rating = "A";
        else if (volatilityPct >= 0.25m || expectedUpPct >= 0.2m || expectedDownPct >= 0.2m) rating = "B";

        var rationale = "30dk: " + string.Join(" | ", rationaleParts);
        var detailedRationale = "Bakılan veriler: " + string.Join("; ", dataSourcesUsed) + ". Özet: " + rationale;

        return new FastAlSatResult
        {
            Symbol = symbol,
            CurrentPrice = currentPrice,
            Change24hPct = change24hPct,
            ProbDown30m = probDown30m,
            ProbUp30m = probUp30m,
            ExpectedDownPct = expectedDownPct,
            ExpectedUpPct = expectedUpPct,
            VolatilityPct = Math.Round(volatilityPct, 4),
            MomentumPct = Math.Round(momentumBlend, 4),
            OrderBookImbalance = Math.Round(obImbalance, 4),
            OrderBookPressure = Math.Round(obPressure, 4),
            Rating = rating,
            Rationale = rationale,
            DataSourcesUsed = dataSourcesUsed,
            DetailedRationale = detailedRationale,
            FundingRatePct = fundingRatePct,
            OpenInterest = openInterest,
            BuyVolumeRecent = buyVolume,
            SellVolumeRecent = sellVolume,
            Timestamp = DateTime.Now.ToString("HH:mm:ss")
        };
    }

    private async Task<decimal> SafeGetFundingRateAsync(string symbol)
    {
        try { return await _client.GetFundingRateAsync(symbol).ConfigureAwait(false); }
        catch { return 0; }
    }

    private async Task<decimal> SafeGetOpenInterestAsync(string symbol)
    {
        try { return await _client.GetOpenInterestAsync(symbol).ConfigureAwait(false); }
        catch { return 0; }
    }
}

/// <summary>
/// 30 dakika analiz çıktısı; detay sayfasında dataSourcesUsed ve detailedRationale açıkça gösterilir.
/// </summary>
public class FastAlSatResult
{
    public string Symbol { get; set; } = "";
    public decimal CurrentPrice { get; set; }
    public decimal? Change24hPct { get; set; }
    public decimal ProbDown30m { get; set; }
    public decimal ProbUp30m { get; set; }
    public decimal ExpectedDownPct { get; set; }
    public decimal ExpectedUpPct { get; set; }
    public decimal VolatilityPct { get; set; }
    public decimal MomentumPct { get; set; }
    public decimal OrderBookImbalance { get; set; }
    public decimal OrderBookPressure { get; set; }
    public string Rating { get; set; } = "C";
    public string Rationale { get; set; } = "";
    /// <summary>Detay sayfasında "Bakılan veriler" listesi olarak gösterilir.</summary>
    public List<string> DataSourcesUsed { get; set; } = new();
    public string DetailedRationale { get; set; } = "";
    public decimal FundingRatePct { get; set; }
    public decimal OpenInterest { get; set; }
    public decimal BuyVolumeRecent { get; set; }
    public decimal SellVolumeRecent { get; set; }
    public string Timestamp { get; set; } = "";
}
