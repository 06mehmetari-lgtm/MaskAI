# Hızlı AlSat Analizi — Sayfa Çalışma Dokümantasyonu

Bu belge **TradingBot/HizliAlSatAnalizi** sayfasının tüm akışını, veri kaynaklarını ve algoritmanın nereden türetildiğini açıklar.

---

## 1. Coin Bulma Algoritması — Sadece Tüm Coinler'den mi?

**Evet.** Sayfadaki **coin filtreleme / sıralama algoritması yalnızca "Tüm Coinler"den gelen ham veriden türetilir.**

| Bileşen | Veri kaynağı | Açıklama |
|--------|---------------|----------|
| **Dinamik sorgu (min/max momentum, volatilite)** | Sadece **Tüm Coinler** | `buildDynamicQueryFromWinners(allTimeWinners, …)` — girdi yalnızca `allTimeWinners` / `allTimeWinnersByMinutes`. Başka kaynak yok. |
| **Canlı listede hangi coinler üstte** | Bu dinamik sorgu | `queryForLive = dynamicQueryByMinutes[liveDisplayTimeframe] \|\| dynamicLiveQuery` → `applyDynamicQueryToLive(filtered, queryForLive)`. Liste **GetFastAlSatAnalysis** ile gelir; **filtreleme/sıralama** tamamen Tüm Coinler'den türetilen sorguya göre. |
| **Test (backtest) listesi filtresi** | Aynı dinamik sorgu | `queryForTest = dynamicQueryByMinutes[backtestMins] \|\| dynamicLiveQuery` → `applyDynamicQueryToBacktest(backtestResults, queryForTest)`. Test sonuçları da bu aralığa göre filtrelenir. |

**Özet:**

- **Taranan coin listesi** (hangi semboller analiz edilir): GetFastAlSatAnalysis / GetFastAlSatBacktest ile belirlenir (hacimce ilk 80 coin).
- **Hangi coinlerin "algoritmaya uygun" sayılıp üstte gösterileceği**: **Sadece** Tüm Coinler verisinden hesaplanan `dynamicQueryByMinutes` / `dynamicLiveQuery` (momentum ve volatilite aralığı) ile belirlenir.

Yani "coin bulma algoritması" = Tüm Coinler'den gelen kazananların yüzdelikleri (p5–p95) + pad ile oluşan aralık; canlı ve test bu aralığa göre çalışır.

---

## 2. Sayfa Modları

| Mod | Panel | Açıklama |
|-----|--------|----------|
| **Canlı Tarama** | `#liveModePanel` | Seçilen zaman dilimine (5/10/15/30/45/60 dk) göre GetFastAlSatAnalysis ile taranan coinler; Tüm Coinler'den türetilen dinamik sorgu ile filtrelenip sıralanır. |
| **Test** | `#testModePanel` | Geriye backtest: seçilen süre (15 dk – 24 saat) önce "alsaydık ne olurdu"; sonuçlar aynı dinamik sorguya göre filtrelenir. |
| **Tüm Coinler** | `#allCoinsModePanel` | Ham piyasa verisi: gerçekten yükselen/düşen coinler, nedenleri; algoritma yok. Bu veri aynı zamanda dinamik algoritmanın **tek kaynağı**. |

---

## 3. Veri Akışı

### 3.1 Tüm Coinler verisi (algoritmanın kaynağı)

- **API:** `POST /TradingBot/GetAllCoinsRawMoveAnalysis`  
  Body: `{ lookbackMinutes: 5 | 10 | 15 | 30 | 45 | 60 | … }`
- **Tetiklerme:**
  - Sayfa açıldığında ~100 ms sonra **Tüm zaman dilimlerini tara** otomatik başlar: 5, 10, 15, 30, 45, 60 dk için paralel istek.
  - "Tüm zaman dilimlerini tara" butonu (`#btnRunAllTimeWindows`) veya tek dilim "Tüm Coinleri Analiz Et" (`#btnRunRawMove`).
- **Veri gelişi:**
  - **Çoklu dilim modunda:** Her coin için SignalR `ReceiveRawMarketMoveItem` ile parça parça gelir; `allTimeWinnersByMinutes[minutes]` ve `allTimeWinners` güncellenir; her güncellemede `buildDynamicQueryFromWinners(bucket, null)` ile `dynamicQueryByMinutes[minutes]` yeniden hesaplanır.
  - **Tek dilim (btnRunRawMove):** Fetch ile toplu `data.results` gelir; `rawMarketMoveResults` doldurulur (Tüm Coinler tabloları); çoklu dilim state'i kullanılmaz.
- **State:**
  - `allTimeWinners`: Tüm dilimlerden birleşik liste (her öğe `lookbackMinutes` içerir).
  - `allTimeWinnersByMinutes`: `{ 5: [], 10: [], 15: [], 30: [], 45: [], 60: [] }` — dilim bazlı listeler.
  - `dynamicQueryByMinutes`: `{ 5: { minMom, maxMom, minVol, maxVol, momP5..p95, volP5..p95, winnerCount }, … }` — sadece Tüm Coinler verisinden.

### 3.2 Dinamik sorgunun türetilmesi

- **Fonksiyon:** `buildDynamicQueryFromWinners(winners, filterMinutes)`
  - Girdi: `allTimeWinners` veya `allTimeWinnersByMinutes[minutes]` (sadece Tüm Coinler kaynağı).
  - Sadece **gerçek getiri > 0** olanlar (kazananlar) kullanılır.
  - Momentum blend = `(momentum5mPct + momentum1mPct) / 2`; volatilite = `volatilityPct`.
  - Yüzdelikler: p5, p25, p50, p75, p95 (momentum ve vol için).
  - Aralık: minMom = momP5 − 0.35, maxMom = momP95 + 0.35; minVol/maxVol benzer (vol için min 0 alt sınır).
  - Çıktı: `{ minMom, maxMom, minVol, maxVol, winnerCount, momP5..p95, volP5..p95 }`.

### 3.3 Canlı tarama listesi

- **API:** `POST /TradingBot/GetFastAlSatAnalysis`  
  Body: `{ windowMinutes: 5 | 10 | 15 | 30 | 45 | 60 }` (sayfa `liveDisplayTimeframe` gönderir)
- **Tetiklerme:**
  - Dinamik sorgu ilk hazır olduğunda: `dynamicQueryByMinutes[liveDisplayTimeframe]` set olunca `fetchInitialResults()` çağrılır.
  - Tüm dilimler bitince yedek tetikleme.
  - Periyodik: sayfa açıldıktan 3 sn sonra bir kez, sonra her 90 sn `fetchInitialResults()`.
  - "Canlıyı yenile" butonu (`#btnRefreshFastAlSat`) manuel tetikler.
- **State:** `opportunities` = API'den dönen coin listesi (momentumPct, volatilityPct, probUp30m, rating vb.).
- **Gösterim:** `renderTables(true)`:
  - Arama sekmesi ve sekmeye göre filtre uygulanır.
  - **queryForLive** = `dynamicQueryByMinutes[liveDisplayTimeframe] || dynamicLiveQuery`.
  - Varsa: `applyDynamicQueryToLive(filtered, queryForLive)` — momentum/vol aralığına girenler önce ve sıralı; kimse girmiyorsa tüm liste merkeze uzaklığa göre sıralanır.
  - "— dinamik algoritmaya göre" rozeti (`#liveAlgorithmFilterBadge`) sorgu varken gösterilir.

### 3.4 Test (backtest)

- **API:** `POST /TradingBot/GetFastAlSatBacktest`  
  Body: `{ lookbackMinutes: 15 | 30 | … | 1440 }`
- **Tetiklerme:** Sadece "Test Çalıştır" (`#btnRunBacktest`).
- **State:** `backtestResults` = API'den dönen liste (algorithmMomentumPct, algorithmVolatilityPct, actualReturnPct, algorithmSaid vb.).
- **Gösterim:** `renderBacktestTables()`:
  - `backtestMins` = seçilen süre (backtestLookback).
  - **queryForTest** = `dynamicQueryByMinutes[backtestMins] || dynamicLiveQuery`.
  - `toShow` = `applyDynamicQueryToBacktest(backtestResults, queryForTest)` — sadece bu aralığa giren test kayıtları listelenir.
  - "Dinamik algoritmaya göre filtreleniyor (X/Y coin, Z dk aralığı)" notu (`#backtestDynamicFilterNote`) gösterilir.

---

## 4. Zaman Dilimi Seçimi

- **Tüm Coinler paneli:** `#timeframeFilterPills` — Tümü / 5 / 10 / 15 / 30 / 45 / 60 dk. Seçilen dilim: `selectedTimeframeFilter`. Dinamik sorgu ve Tüm Coinler tabloları buna göre: `dynamicLiveQuery = dynamicQueryByMinutes[selectedTimeframeFilter]` veya ilk dolu dilim.
- **Canlı panel:** `#liveTimeframeTabs` — 5 / 10 / 15 / 30 / 45 / 60 dk. Seçilen: `liveDisplayTimeframe`. Canlı tarama isteği ve filtreleme bu dilime göre: `windowMinutes = liveDisplayTimeframe`, `queryForLive = dynamicQueryByMinutes[liveDisplayTimeframe] || dynamicLiveQuery`.

---

## 5. API Özeti

| Endpoint | Amaç | Algoritma kaynağı |
|----------|------|-------------------|
| `GetAllCoinsRawMoveAnalysis` | Tüm Coinler ham veri (yükselen/düşen, nedenleri) | — (bu veri algoritmanın girdisi) |
| `GetFastAlSatAnalysis` | Canlı tarama: derece, ihtimal, momentum, vol | Sadece liste; filtre Tüm Coinler'den türetilen sorgu |
| `GetFastAlSatBacktest` | Geçmişte "alsaydık" sonucu | Sonuçlar Tüm Coinler'den türetilen sorgu ile filtrelenir |

---

## 6. Önemli State Değişkenleri (front-end)

| Değişken | Anlamı |
|----------|--------|
| `allTimeWinners` | Tüm Coinler'den gelen tüm kayıtlar (dilim bilgili) |
| `allTimeWinnersByMinutes` | Dilim bazlı Tüm Coinler listeleri |
| `dynamicQueryByMinutes` | Dilim bazlı dinamik sorgu (sadece Tüm Coinler'den) |
| `dynamicLiveQuery` | Seçilen Tüm Coinler sekmesine göre kullanılan sorgu (canlı/Test için referans) |
| `opportunities` | Canlı tarama sonuçları (GetFastAlSatAnalysis) |
| `backtestResults` | Test sonuçları (GetFastAlSatBacktest) |
| `liveDisplayTimeframe` | Canlı sekmede seçili zaman dilimi (5..60) |
| `selectedTimeframeFilter` | Tüm Coinler panelinde seçili dilim (5..60 veya Tümü) |

---

## 7. Kısa Özet

- **Coin bulma/filtreleme algoritması sadece Tüm Coinler'den gelen veri ile çalışır:** `buildDynamicQueryFromWinners` yalnızca `allTimeWinners` / `allTimeWinnersByMinutes` ile beslenir; canlı ve test listeleri bu sorguya göre filtrelenir/sıralanır.
- **Canlı liste:** GetFastAlSatAnalysis ile gelir; gösterim ve sıralama Tüm Coinler'den türetilen `queryForLive` ile yapılır.
- **Test listesi:** GetFastAlSatBacktest ile gelir; gösterim Tüm Coinler'den türetilen `queryForTest` ile filtrelenir (Dinamik algoritmaya göre filtreleniyor notu ile).

Bu sayfa böylece **tek bir algoritma kaynağına** (Tüm Coinler ham raporları) dayanır; canlı ve test bu kaynaktan türetilen dinamik sorguya göre çalışır.
