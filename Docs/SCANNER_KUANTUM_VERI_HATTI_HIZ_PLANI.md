# Kuantum Veri Hattı – Hız ve Kapsam Planı

## Mevcut Durum (İnceleme)

- **Veri akışı:** TradingBot/Scanner sayfası, arka planda çalışan **CryptoAIService** ile sürekli tarama yapar. Tarama sonuçları **MarketCache**’e yazılır; sayfa `ScanMarket` API ile cache’den okur.
- **MarketScanner.ScanMarketAsync:** Binance’ten tüm ticker’lar çekilir, USDT/FDUSD vb. pariteler filtrelenir, **TPL Dataflow** ile paralel analiz yapılır.
- **CoinAnalyzer.AnalyzeAsync:** Her sembol için 6 API çağrısı paralel (ticker, 1m/5m/1h/4h klines, orderbook).

### Tespit Edilen Darboğazlar

| Nokta | Önceki | Etki |
|--------|--------|------|
| Coin başına yapay gecikme | 50 ms (market), 25 ms (portfolio) | Toplam süreyi ciddi artırıyordu |
| Paralellik | 20 (market), 10 (portfolio) | Aynı anda daha az coin analiz ediliyordu |
| Coin sayısı sınırı | topN parametresi kullanılmıyordu; tüm liste besleniyordu | Sınır yoktu ama topN=200/2000 ile çağrılıyordu, parametre kullanılmadığı için fiilen “tümü” taranıyordu |

---

## Yapılan Değişiklikler (Uygulama)

### 1. MarketScanner.ScanMarketAsync

- **Gecikme kaldırıldı:** Coin başına `Task.Delay(50)` kaldırıldı → Analiz süresi belirleyici; yapay bekleme yok.
- **Paralellik artırıldı:** `MaxDegreeOfParallelism`: 20 → **45**.
- **topN davranışı netleştirildi:**
  - **topN ≤ 0:** Çekilen **tüm** coinler taranır (sınır yok).
  - **topN > 0:** Hacme göre sıralanmış listeden ilk **topN** coin taranır (hızlı tarama için isteğe bağlı).

### 2. MarketScanner.ScanSymbolsAsync (Portfolio taraması)

- **Gecikme kaldırıldı:** `Task.Delay(25)` kaldırıldı.
- **Paralellik artırıldı:** `MaxDegreeOfParallelism`: 10 → **28**.

### 3. CryptoAIService

- **Tüm coin taraması:** `ScanMarketAsync(2000)` → `ScanMarketAsync(0)`.
- Böylece Kuantum Veri Hattı her döngüde **çekilen tüm coinleri** tarar; sayı sınırı yok.

---

## Beklenen Etki

- **Süre:** 50 ms × (coin sayısı / 20) kadar yapay gecikme kalktı. Örnek: 1000 coin → ~2,5 sn kazanç + daha yüksek paralellik ile toplam tarama süresi belirgin azalır.
- **Kapsam:** topN=0 ile Binance’ten gelen tüm uygun pariteler taranır; sınır yok.
- **Binance limitleri:** Sembol başına ~6 istek, 45 paralel iş → dakikada ağırlık limitine (örn. 1200) dikkat edilmeli. Limit aşımı görülürse `MaxDegreeOfParallelism` 35–40 seviyesine çekilebilir veya opsiyonel kısa throttle eklenebilir.

---

## En Üst Seviye Tarama Sistemi (Uygulandı)

- **appsettings:** `ScanMaxDegreeOfParallelism`, `ScanTopN` (0 = tümü) ile ayar üzerinden paralellik ve “ilk N coin” sınırı.
- **Rate limit:** Binance 429'da Retry-After header veya exponential backoff (max 60s) ile otomatik toparlanma (BinanceRestClient).
- **Öncelik sırası:** Hacim/yeni fiyat değişimi gibi kriterlere göre coin sıralaması ile “önemli” coinlerin daha erken analiz edilmesi.

Bu plan, Kuantum Veri Hattı’nın hem daha hızlı hem de **sınırsız coin sayısı** ile çalışması için uygulandı.
