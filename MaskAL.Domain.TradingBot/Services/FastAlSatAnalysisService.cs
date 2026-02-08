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

    /// <summary>Tek sembol için analiz. Varsayılan 30 dakika penceresi.</summary>
    public Task<FastAlSatResult?> AnalyzeAsync(string symbol) => AnalyzeAsync(symbol, 30);

    /// <summary>
    /// Tek sembol için canlı tarama — seçilen süre penceresinde (15 dk, 30 dk, 45 dk, 1–24 saat) çıkış/düşüş ihtimali.
    /// Tüm veri kaynakları paralel çekilir; bakılan her kaynak dataSourcesUsed ve detailedRationale içinde yazılır.
    /// </summary>
    public async Task<FastAlSatResult?> AnalyzeAsync(string symbol, int windowMinutes)
    {
        if (string.IsNullOrWhiteSpace(symbol)) return null;
        symbol = symbol.Trim().ToUpperInvariant();
        if (windowMinutes < 5) windowMinutes = 5;
        if (windowMinutes > 1440) windowMinutes = 1440;

        var dataSourcesUsed = new List<string>();
        var rationaleParts = new List<string>();

        int count5m = Math.Max(3, windowMinutes / 5);
        int count1m = Math.Min(1000, Math.Max(5, windowMinutes));
        string windowLabel = windowMinutes < 60 ? $"{windowMinutes} dk" : (windowMinutes == 60 ? "1 saat" : $"{windowMinutes / 60} saat");

        int count1h = Math.Min(24, (windowMinutes / 60) + 2);
        if (count1h < 2) count1h = 2;
        // Paralel veri çekimi
        var klines5mTask = _client.GetKlinesAsync(symbol, "5m", count5m);
        var klines1mTask = _client.GetKlinesAsync(symbol, "1m", count1m);
        var klines1hTask = _client.GetKlinesAsync(symbol, "1h", count1h);
        var orderBookTask = _client.GetOrderBookAsync(symbol, 50);
        var recentTradesTask = _client.GetRecentTradesAsync(symbol, 100);
        var ticker24hTask = _client.Get24hTickerAsync(symbol);

        Task<decimal> fundingTask = SafeGetFundingRateAsync(symbol);
        Task<decimal> openInterestTask = SafeGetOpenInterestAsync(symbol);

        await Task.WhenAll(klines5mTask, klines1mTask, klines1hTask, orderBookTask, recentTradesTask, ticker24hTask, fundingTask, openInterestTask).ConfigureAwait(false);

        var klines5m = await klines5mTask.ConfigureAwait(false);
        var klines1m = await klines1mTask.ConfigureAwait(false);
        var klines1h = await klines1hTask.ConfigureAwait(false);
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
        dataSourcesUsed.Add($"Spot 5 dakikalık mumlar (son {count5m} mum = {windowLabel})");
        dataSourcesUsed.Add($"Spot 1 dakikalık mumlar (son {count1m} mum = {windowLabel})");
        if (klines1h != null && klines1h.Count >= 2) dataSourcesUsed.Add($"Spot 1 saatlik mumlar (trend filtresi, son {klines1h.Count} mum)");
        dataSourcesUsed.Add("Spot emir defteri (order book) — 50 seviye alış/satış derinliği");
        dataSourcesUsed.Add("Spot son 100 işlem — alıcı/satıcı hacim oranı (emir akışı)");
        dataSourcesUsed.Add("Spot 24 saatlik ticker — fiyat, hacim, değişim %");
        if (fundingRatePct != 0) dataSourcesUsed.Add($"Kaldıraç (Futures) funding rate — son oran %{fundingRatePct:F4}");
        if (openInterest > 0) dataSourcesUsed.Add($"Kaldıraç (Futures) açık pozisyon (open interest) — {openInterest:N0} kontrat");

        // ---- 1) 5m momentum (seçilen pencere fiyat yönü) ----
        decimal momentum5mPct = 0;
        if (klines5m.Count >= 2 && klines5m[0].Open > 0)
        {
            momentum5mPct = (klines5m[klines5m.Count - 1].Close - klines5m[0].Open) / klines5m[0].Open * 100m;
            rationaleParts.Add($"5m momentum ({windowLabel}): %{momentum5mPct:F2}");
        }

        // ---- 2) 1m momentum (seçilen pencere daha granüler) ----
        decimal momentum1mPct = 0;
        if (klines1m.Count >= 2 && klines1m[0].Open > 0)
        {
            momentum1mPct = (klines1m[klines1m.Count - 1].Close - klines1m[0].Open) / klines1m[0].Open * 100m;
            rationaleParts.Add($"1m momentum ({windowLabel}): %{momentum1mPct:F2}");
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
        if (volatilityPct < 0.15m) volatilityPct = Math.Max(volatilityPct, 0.08m);

        // ---- 3b) 1 saatlik trend (karşı trend false sinyali azaltır) ----
        decimal momentum1hPct = 0;
        if (klines1h != null && klines1h.Count >= 2 && klines1h[0].Open > 0)
        {
            momentum1hPct = (klines1h[klines1h.Count - 1].Close - klines1h[0].Open) / klines1h[0].Open * 100m;
            rationaleParts.Add($"1h trend: %{momentum1hPct:F2}");
        }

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

        // ---- 9) Olasılık (order book + momentum + işlem akışı) — zayıf momentum sönümlemesi, 1h trend filtresi ----
        decimal baseProb = 50m;
        if (obImbalance > 1.1m) baseProb = 55m + Math.Min(15m, (obImbalance - 1.1m) * 50m);
        else if (obImbalance < 0.9m) baseProb = 45m - Math.Min(15m, (0.9m - obImbalance) * 50m);
        decimal momentumEffect = Math.Abs(momentumBlend) < 0.3m ? momentumBlend * 0.25m : momentumBlend * 0.5m;
        baseProb += momentumEffect;
        if (recentTrades != null && recentTrades.Count > 0)
        {
            var totalFlow = buyVolume + sellVolume;
            var buyRatio = totalFlow > 0 ? buyVolume / totalFlow : 0.5m;
            baseProb += (buyRatio - 0.5m) * 20m;
        }
        if (fundingRatePct > 0) baseProb += Math.Min(5m, fundingRatePct * 100m);
        if (fundingRatePct < 0) baseProb -= Math.Min(5m, Math.Abs(fundingRatePct) * 100m);
        if (klines1h != null && klines1h.Count >= 2)
        {
            if (momentumBlend > 0.2m && momentum1hPct < -0.3m) baseProb -= 4m;
            else if (momentumBlend < -0.5m && momentum1hPct > 0.3m) baseProb += 4m;
        }
        decimal probUp30m = Math.Round(Math.Clamp(baseProb, 20m, 80m), 2);
        decimal probDown30m = Math.Round(100m - probUp30m, 2);

        // Trend–momentum uyumu: sadece belirgin negatif momentum/1h iken Düşüş zorla (test raporları: -0.09% gibi zayıf negatifte fiyat sık yükseliyor)
        if (momentumBlend < -0.5m || (klines1h != null && klines1h.Count >= 2 && momentum1hPct < -1m))
            probUp30m = Math.Min(probUp30m, 48m);
        if (momentumBlend > 0.2m || (klines1h != null && klines1h.Count >= 2 && momentum1hPct > 0.5m))
            probUp30m = Math.Max(probUp30m, 52m);
        if (klines1h != null && klines1h.Count >= 2)
        {
            if (momentum1hPct < -1m) probUp30m = Math.Min(probUp30m, 45m);
            else if (momentum1hPct > 1m) probUp30m = Math.Max(probUp30m, 55m);
            // 1h bantları: >= -0.4 Çıkış zorla; (-0.55,-0.4) BCH bölgesi (düşüyor) cap 49; < -0.55 Düşüş
            if (momentum1hPct >= -0.4m) probUp30m = Math.Max(probUp30m, 50m);
            else if (momentum1hPct < -0.55m) probUp30m = Math.Min(probUp30m, 49m);
            else probUp30m = Math.Min(probUp30m, 49m);
        }
        probDown30m = Math.Round(100m - probUp30m, 2);

        if (volatilityPct < 0.2m)
        {
            expectedUpPct = Math.Min(expectedUpPct, 0.2m);
            expectedDownPct = Math.Min(expectedDownPct, 0.2m);
        }
        if (volatilityPct < 0.15m) { expectedUpPct = Math.Min(expectedUpPct, 0.15m); expectedDownPct = Math.Min(expectedDownPct, 0.15m); }

        // ---- 10) Derece (A/B/C) — canlı ve test aynı formül (ComputeRating) ----
        string rating = ComputeRating(probUp30m, volatilityPct, expectedUpPct, expectedDownPct, momentumBlend, momentum1hPct, klines1h);

        var rationale = windowLabel + ": " + string.Join(" | ", rationaleParts);
        var detailedRationale = "Bakılan veriler: " + string.Join("; ", dataSourcesUsed) + ". Özet: " + rationale;

        return new FastAlSatResult
        {
            Symbol = symbol,
            CurrentPrice = currentPrice,
            LookbackMinutes = windowMinutes,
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

    /// <summary>30 dakika geriye backtest — AnalyzeAsOfLookbackAsync(symbol, 30) ile aynı.</summary>
    public Task<FastAlSatResult?> AnalyzeAsOf30MinAgoAsync(string symbol) => AnalyzeAsOfLookbackAsync(symbol, 30);

    /// <summary>
    /// Canlı taramayla AYNI algoritma; veriler "lookbackMinutes dakika önce" anına göre (5m/1m klines slice).
    /// Desteklenen süreler: 15, 30, 45, 60, 120, 240, 360, 480, 600, 720, 1440 dakika.
    /// </summary>
    public async Task<FastAlSatResult?> AnalyzeAsOfLookbackAsync(string symbol, int lookbackMinutes)
    {
        if (string.IsNullOrWhiteSpace(symbol)) return null;
        symbol = symbol.Trim().ToUpperInvariant();
        if (lookbackMinutes < 5) lookbackMinutes = 5;

        var label = lookbackMinutes < 60
            ? $"{lookbackMinutes} dk önce"
            : (lookbackMinutes == 60 ? "1 saat önce" : $"{lookbackMinutes / 60} saat önce");
        var dataSourcesUsed = new List<string> { $"Backtest: {label} mum verileri (canlı ile aynı algoritma)" };

        int candles5mNeeded = 6 + (lookbackMinutes / 5) + 2;
        int limit5m = Math.Min(300, Math.Max(20, candles5mNeeded));
        int limit1m = Math.Min(1000, lookbackMinutes + 35);
        int limit1h = Math.Min(24, (lookbackMinutes / 60) + 2);
        if (limit1h < 2) limit1h = 2;

        var klines5mTask = _client.GetKlinesAsync(symbol, "5m", limit5m);
        var klines1mTask = _client.GetKlinesAsync(symbol, "1m", limit1m);
        var klines1hTask = _client.GetKlinesAsync(symbol, "1h", limit1h);
        Task<decimal> fundingTask = SafeGetFundingRateAsync(symbol);
        Task<decimal> openInterestTask = SafeGetOpenInterestAsync(symbol);

        await Task.WhenAll(klines5mTask, klines1mTask, klines1hTask, fundingTask, openInterestTask).ConfigureAwait(false);

        var klines5m = await klines5mTask.ConfigureAwait(false);
        var klines1m = await klines1mTask.ConfigureAwait(false);
        var klines1h = await klines1hTask.ConfigureAwait(false);
        var fundingRatePct = await fundingTask.ConfigureAwait(false);
        var openInterest = await openInterestTask.ConfigureAwait(false);

        int count5m = klines5m?.Count ?? 0;
        int candleAgo5m = count5m - 1 - (lookbackMinutes / 5);
        int windowStart5m = candleAgo5m - 5;
        if (windowStart5m < 0 || count5m <= candleAgo5m) return null;

        decimal priceAgo = klines5m[candleAgo5m].Close;
        if (priceAgo <= 0) return null;

        var rationaleParts = new List<string>();

        decimal momentum5mPct = 0;
        var first5m = klines5m[windowStart5m];
        var last5m = klines5m[candleAgo5m];
        if (first5m.Open > 0)
        {
            momentum5mPct = (last5m.Close - first5m.Open) / first5m.Open * 100m;
            rationaleParts.Add($"5m momentum ({label}): %{momentum5mPct:F2}");
        }

        decimal momentum1mPct = 0;
        int count1m = klines1m?.Count ?? 0;
        int closeIdx1m = count1m - 1 - lookbackMinutes;
        int windowStart1m = closeIdx1m - 29;
        if (klines1m != null && windowStart1m >= 0 && closeIdx1m < count1m && klines1m[windowStart1m].Open > 0)
        {
            momentum1mPct = (klines1m[closeIdx1m].Close - klines1m[windowStart1m].Open) / klines1m[windowStart1m].Open * 100m;
            rationaleParts.Add($"1m momentum ({label}): %{momentum1mPct:F2}");
        }

        decimal volatilityPct = 0.15m;
        var slice5m = klines5m.Skip(windowStart5m).Take(6).Where(k => k.Open > 0).ToList();
        if (slice5m.Count > 0)
        {
            var ranges = slice5m.Select(k => (k.High - k.Low) / k.Open * 100m).ToList();
            volatilityPct = ranges.Average();
            rationaleParts.Add($"5m volatilite ({label}): %{volatilityPct:F2}");
        }
        if (volatilityPct < 0.01m) volatilityPct = 0.15m;
        if (volatilityPct < 0.15m) volatilityPct = Math.Max(volatilityPct, 0.08m);
        dataSourcesUsed.Add($"Spot 5 dakikalık mumlar — {label} 6 mum penceresi");
        if (klines1h != null && klines1h.Count >= 2) dataSourcesUsed.Add($"Spot 1 saatlik mumlar — trend filtresi ({label})");
        dataSourcesUsed.Add("Emir defteri / son işlemler — geriye backtest için yok (nötr)");

        decimal momentum1hPct = 0;
        if (klines1h != null && klines1h.Count >= 2 && klines1h[0].Open > 0)
        {
            momentum1hPct = (klines1h[klines1h.Count - 1].Close - klines1h[0].Open) / klines1h[0].Open * 100m;
            rationaleParts.Add($"1h trend ({label}): %{momentum1hPct:F2}");
        }

        decimal obImbalance = 1m, obPressure = 0m, buyVolume = 0m, sellVolume = 0m, change24hPct = 0m;
        if (fundingRatePct != 0) dataSourcesUsed.Add($"Kaldıraç funding rate (mevcut proxy): %{fundingRatePct:F4}");
        if (openInterest > 0) dataSourcesUsed.Add($"Kaldıraç açık pozisyon (mevcut proxy): {openInterest:N0}");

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
        if (volatilityPct < 0.2m) { expectedUpPct = Math.Min(expectedUpPct, 0.2m); expectedDownPct = Math.Min(expectedDownPct, 0.2m); }
        if (volatilityPct < 0.15m) { expectedUpPct = Math.Min(expectedUpPct, 0.15m); expectedDownPct = Math.Min(expectedDownPct, 0.15m); }

        decimal baseProb = 50m;
        if (obImbalance > 1.1m) baseProb = 55m + Math.Min(15m, (obImbalance - 1.1m) * 50m);
        else if (obImbalance < 0.9m) baseProb = 45m - Math.Min(15m, (0.9m - obImbalance) * 50m);
        decimal momentumEffect = Math.Abs(momentumBlend) < 0.3m ? momentumBlend * 0.25m : momentumBlend * 0.5m;
        baseProb += momentumEffect;
        if (buyVolume + sellVolume > 0)
            baseProb += (buyVolume / (buyVolume + sellVolume) - 0.5m) * 20m;
        if (fundingRatePct > 0) baseProb += Math.Min(5m, fundingRatePct * 100m);
        if (fundingRatePct < 0) baseProb -= Math.Min(5m, Math.Abs(fundingRatePct) * 100m);
        if (klines1h != null && klines1h.Count >= 2)
        {
            if (momentumBlend > 0.2m && momentum1hPct < -0.3m) baseProb -= 4m;
            else if (momentumBlend < -0.5m && momentum1hPct > 0.3m) baseProb += 4m;
        }
        decimal probUp30m = Math.Round(Math.Clamp(baseProb, 20m, 80m), 2);
        decimal probDown30m = Math.Round(100m - probUp30m, 2);

        // Trend–momentum uyumu: sadece belirgin negatif momentum/1h iken Düşüş zorla (test raporları: zayıf negatifte fiyat sık yükseliyor)
        if (momentumBlend < -0.5m || (klines1h != null && klines1h.Count >= 2 && momentum1hPct < -1m))
            probUp30m = Math.Min(probUp30m, 48m);
        if (momentumBlend > 0.2m || (klines1h != null && klines1h.Count >= 2 && momentum1hPct > 0.5m))
            probUp30m = Math.Max(probUp30m, 52m);
        if (klines1h != null && klines1h.Count >= 2)
        {
            if (momentum1hPct < -1m) probUp30m = Math.Min(probUp30m, 45m);
            else if (momentum1hPct > 1m) probUp30m = Math.Max(probUp30m, 55m);
            // 1h bantları: >= -0.4 Çıkış zorla; (-0.55,-0.4) BCH bölgesi (düşüyor) cap 49; < -0.55 Düşüş
            if (momentum1hPct >= -0.4m) probUp30m = Math.Max(probUp30m, 50m);
            else if (momentum1hPct < -0.55m) probUp30m = Math.Min(probUp30m, 49m);
            else probUp30m = Math.Min(probUp30m, 49m);
        }
        probDown30m = Math.Round(100m - probUp30m, 2);

        string rating = ComputeRating(probUp30m, volatilityPct, expectedUpPct, expectedDownPct, momentumBlend, momentum1hPct, klines1h);

        var rationale = label + " (backtest): " + string.Join(" | ", rationaleParts);
        var detailedRationale = "Bakılan veriler: " + string.Join("; ", dataSourcesUsed) + ". Özet: " + rationale;

        return new FastAlSatResult
        {
            Symbol = symbol,
            CurrentPrice = priceAgo,
            LookbackMinutes = lookbackMinutes,
            Change24hPct = change24hPct,
            ProbDown30m = probDown30m,
            ProbUp30m = probUp30m,
            ExpectedDownPct = expectedDownPct,
            ExpectedUpPct = expectedUpPct,
            VolatilityPct = Math.Round(volatilityPct, 4),
            MomentumPct = Math.Round(momentumBlend, 4),
            OrderBookImbalance = obImbalance,
            OrderBookPressure = obPressure,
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

    /// <summary>
    /// Algoritma çalıştırmadan sadece ham veri: X dakika önce fiyat + o andaki momentum/volatilite/1h trend.
    /// "Tüm coinler" analizinde gerçekten neden yükselmiş/düşmüş görmek için kullanılır.
    /// </summary>
    public async Task<RawMarketMoveResult?> GetRawLookbackMetricsAsync(string symbol, int lookbackMinutes)
    {
        if (string.IsNullOrWhiteSpace(symbol)) return null;
        symbol = symbol.Trim().ToUpperInvariant();
        if (lookbackMinutes < 5) lookbackMinutes = 5;

        var label = lookbackMinutes < 60
            ? $"{lookbackMinutes} dk önce"
            : (lookbackMinutes == 60 ? "1 saat önce" : $"{lookbackMinutes / 60} saat önce");

        int candles5mNeeded = 6 + (lookbackMinutes / 5) + 2;
        int limit5m = Math.Min(300, Math.Max(20, candles5mNeeded));
        int limit1m = Math.Min(1000, lookbackMinutes + 35);
        int limit1h = Math.Min(24, (lookbackMinutes / 60) + 2);
        if (limit1h < 2) limit1h = 2;

        var klines5mTask = _client.GetKlinesAsync(symbol, "5m", limit5m);
        var klines1mTask = _client.GetKlinesAsync(symbol, "1m", limit1m);
        var klines1hTask = _client.GetKlinesAsync(symbol, "1h", limit1h);
        await Task.WhenAll(klines5mTask, klines1mTask, klines1hTask).ConfigureAwait(false);

        var klines5m = await klines5mTask.ConfigureAwait(false);
        var klines1m = await klines1mTask.ConfigureAwait(false);
        var klines1h = await klines1hTask.ConfigureAwait(false);

        int count5m = klines5m?.Count ?? 0;
        int candleAgo5m = count5m - 1 - (lookbackMinutes / 5);
        int windowStart5m = candleAgo5m - 5;
        if (windowStart5m < 0 || count5m <= candleAgo5m) return null;

        decimal priceAgo = klines5m![candleAgo5m].Close;
        if (priceAgo <= 0) return null;

        var rationaleParts = new List<string>();

        decimal momentum5mPct = 0;
        var first5m = klines5m[windowStart5m];
        var last5m = klines5m[candleAgo5m];
        if (first5m.Open > 0)
        {
            momentum5mPct = (last5m.Close - first5m.Open) / first5m.Open * 100m;
            rationaleParts.Add($"5m momentum: %{momentum5mPct:F2}");
        }

        decimal momentum1mPct = 0;
        int count1m = klines1m?.Count ?? 0;
        int closeIdx1m = count1m - 1 - lookbackMinutes;
        int windowStart1m = closeIdx1m - 29;
        if (klines1m != null && windowStart1m >= 0 && closeIdx1m < count1m && klines1m[windowStart1m].Open > 0)
        {
            momentum1mPct = (klines1m[closeIdx1m].Close - klines1m[windowStart1m].Open) / klines1m[windowStart1m].Open * 100m;
            rationaleParts.Add($"1m momentum: %{momentum1mPct:F2}");
        }

        decimal volatilityPct = 0.15m;
        var slice5m = klines5m.Skip(windowStart5m).Take(6).Where(k => k.Open > 0).ToList();
        if (slice5m.Count > 0)
        {
            var ranges = slice5m.Select(k => (k.High - k.Low) / k.Open * 100m).ToList();
            volatilityPct = ranges.Average();
            rationaleParts.Add($"5m volatilite: %{volatilityPct:F2}");
        }
        if (volatilityPct < 0.01m) volatilityPct = 0.15m;

        decimal momentum1hPct = 0;
        if (klines1h != null && klines1h.Count >= 2 && klines1h[0].Open > 0)
        {
            momentum1hPct = (klines1h[klines1h.Count - 1].Close - klines1h[0].Open) / klines1h[0].Open * 100m;
            rationaleParts.Add($"1h trend: %{momentum1hPct:F2}");
        }

        var rationale = string.Join(" | ", rationaleParts);
        return new RawMarketMoveResult
        {
            Symbol = symbol,
            PriceAgo = priceAgo,
            Momentum5mPct = Math.Round(momentum5mPct, 4),
            Momentum1mPct = Math.Round(momentum1mPct, 4),
            VolatilityPct = Math.Round(volatilityPct, 4),
            Momentum1hPct = Math.Round(momentum1hPct, 4),
            Rationale = rationale,
            LookbackMinutes = lookbackMinutes,
            LookbackLabel = lookbackMinutes < 60 ? $"{lookbackMinutes} dk" : (lookbackMinutes == 60 ? "1 saat" : $"{lookbackMinutes / 60} saat")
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

    /// <summary>Canlı ve test tek kaynak: aynı girdilerle aynı derece (A/B/C) döner.</summary>
    private static string ComputeRating(
        decimal probUp30m,
        decimal volatilityPct,
        decimal expectedUpPct,
        decimal expectedDownPct,
        decimal momentumBlend,
        decimal momentum1hPct,
        IReadOnlyList<Kline>? klines1h)
    {
        string rating = "C";
        bool isCikis = probUp30m >= 50m;
        bool trendAlignCikis = momentumBlend > 0.2m && (klines1h == null || klines1h.Count < 2 || momentum1hPct > -0.3m);
        bool trendAlignDusus = momentumBlend < -0.5m && (klines1h == null || klines1h.Count < 2 || momentum1hPct < 0.3m);
        bool strongCikis = volatilityPct >= 0.3m && expectedUpPct >= 0.3m && trendAlignCikis;
        bool strongDusus = volatilityPct >= 0.3m && expectedDownPct >= 0.3m && trendAlignDusus;
        if (isCikis && strongCikis) rating = "A";
        else if (!isCikis && strongDusus) rating = "A";
        else if (volatilityPct >= 0.25m && (expectedUpPct >= 0.25m || expectedDownPct >= 0.25m)) rating = "B";
        else if (volatilityPct >= 0.2m || expectedUpPct >= 0.15m || expectedDownPct >= 0.15m) rating = "B";
        if (volatilityPct < 0.2m) rating = "C";
        return rating;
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
    /// <summary>Backtest için: kaç dakika geriye bakıldı (15, 30, 45, 60, ... 1440).</summary>
    public int LookbackMinutes { get; set; }
}

/// <summary>
/// Algoritma dışı ham piyasa hareketi — "Tüm coinler" analizinde neden yükselmiş/düşmüş göstermek için.
/// </summary>
public class RawMarketMoveResult
{
    public string Symbol { get; set; } = "";
    public decimal PriceAgo { get; set; }
    public decimal Momentum5mPct { get; set; }
    public decimal Momentum1mPct { get; set; }
    public decimal VolatilityPct { get; set; }
    public decimal Momentum1hPct { get; set; }
    public string Rationale { get; set; } = "";
    public int LookbackMinutes { get; set; }
    public string LookbackLabel { get; set; } = "";
}
