# TradingBot Portfolio — Zarar Etmeme, Sürekli İşlem ve Derinlik Analizi: Üst Seviye Plan

**Tarih:** 2026-02-07  
**Amaç:** Portfolio sayfası ve servislerini araştırmak; **zarar etmemek** ile **sürekli işlem yapabilmek** dengesini üst seviye matematikle kurmak; **derinlik (order book)** verisinden anlık analiz çıkarmak.  
**Hedef:** Muazzam bir akış ve modül planı — tek dokümanda.

---

## BÖLÜM 1 — PORTFOLIO SAYFASI VE SERVİSLER: GELEN BİLGİLER VE EKSİKLER

### 1.1 Mevcut Veri Akışı (Özet)

```
[Kullanıcı] → Portfolio.cshtml
    ↓
GetPortfolio(userId, skipPriceUpdate)  [2s: skip=true, 15s: full]
    ↓
TradingBotController.GetPortfolio
    → WalletService.GetWallet / CreateWallet
    → (skipPriceUpdate=false) PositionService.UpdateAllPositionPricesAsync
    → (skipPriceUpdate=false) OrderExecutor.ProcessPendingLadderOrdersAsync
    → (skipPriceUpdate=false) PositionService.UpdatePositionsRiskAsync (SL/TP tetikleme)
    → PositionService.GetOpenPositions
    → OrderExecutor.GetOrders(userId)
    → TradeHistoryService.GetRecentTrades, GetStats
    → WalletService.UpdateTotalValue
    ↓
JSON: wallet, positions, orders, recentTrades, stats
```

**SignalR (Kuantum Veri Hattı):**

- `ReceivePortfolioScanProgress` → tarama ilerlemesi + son taramada yapılan SL/TP ve kademe değişiklikleri (`changes`).
- `ReceiveAIOpportunity` → Scanner fırsatları (AAA/AA/A).
- `ReceiveBotBuy` → Bot alım yaptığında sayfa yenilenir + tarama tetiklenir.

**Portfolio taraması:**

- `StartPortfolioScan` → sadece **açık pozisyon + bekleyen emirdeki** semboller taranır.
- `RunPortfolioScanAsync`: Scanner.ScanSymbolsAsync → her analiz için ApplyAnalysisToPosition (SL/TP hafıza kurallı), ApplyAnalysisToPendingOrders; dump tespiti → EMERGENCY_DUMP satış.

---

### 1.2 GetPortfolio Yanıtında Gönderilen Alanlar

| Grup        | Alanlar |
|------------|---------|
| **wallet** | initialBalance, currentBalance, lockedBalance, totalValue, totalPnL, totalPnLPercent |
| **positions** | id, symbol, quantity, entryPrice, currentPrice, unrealizedPnL, unrealizedPnLPercent, investedAmount, currentValue, duration, rationale, **sl, tp**, r2, triggerSource, trailingStopEnabled, entryStrategy, lifecycleState, stage1/2/3Filled, riskPerTradeUsdt, maxLossAllowedUsdt, plannedEntryPrice2/3, trailingActivationPercent, trailingStepPercent, lastTrailingUpdateAt |
| **orders** | id, symbol, side, type, price, qty, status, rationale, isLadder, stage, executedAt, createdAt |
| **recentTrades** | symbol, side, quantity, entryPrice, exitPrice, realizedPnL, realizedPnLPercent, commission, closedAt, duration, closeReason |
| **stats** | totalTrades, winningTrades, losingTrades, winRate, totalPnL, totalProfit, totalLoss, averagePnL, bestTrade, worstTrade, averageDuration, totalCommission, maxDrawdown, currentWinStreak, currentLossStreak, maxWinStreak, maxLossStreak |

---

### 1.3 Tespit Edilen Eksikler (Portfolio + Servisler)

| # | Eksik | Etki | Öneri |
|---|--------|------|--------|
| 1 | **Trade Memory alanları API’de yok** | UI, ilk hedef (TP1) ve “akılda kalan” SL/TP görülemiyor | GetPortfolio positions’a ekle: `snapshotTakenAt`, `initialTakeProfitPrice`, `snapshotTP2`, `snapshotTP3`, `snapshotRating`, `stopLossReason`, `snapshotHasBOS`, `snapshotHasCHoCH`, `snapshotHasFVG`, `snapshotTrendDirection`, `partialSellAtTP1Percent` |
| 2 | **InitialStopLoss API’de yok** | Kullanıcı “orijinal stop”u göremez | positions’a `initialStopLoss` ekle |
| 3 | **Günlük zarar / limit bilgisi UI’da yok** | “Zarar etmem” için kalan limit bilinmez | GetPortfolio’ya `riskSummary` ekle: todayRealizedLoss, unrealizedLossOpenPositions, dailyLossLimitUsdt, dailyLossLimitPct, isDailyLimitExceeded, remainingLossBudget |
| 4 | **Pozisyon sayısı / max limit UI’da net değil** | Sürekli alım yaparken tavan bilinmez | riskSummary içinde: openPositionCount, maxOpenPositions, canOpenNewPosition |
| 5 | **Win rate çift çarpım** | TRADINGBOT raporunda: frontend winRate’i tekrar *100 yapıyor | renderStats’ta `winRate` zaten yüzde ise ek çarpma yapma |
| 6 | **Kademe ve risk sadece GetPortfolio’da** | Sayfa kapalıyken ladder dolmuyor, SL/TP tetiklenmiyor | Arka plan job: periyodik ProcessPendingLadderOrdersAsync + UpdatePositionsRiskAsync (TradingBackgroundService veya benzeri) |
| 7 | **Derinlik (order book) Portfolio’da kullanılmıyor** | Anlık likidite / baskı bilgisi yok | Aşağıda Bölüm 3: derinlikten anlık metrikler + isteğe bağlı UI |

---

## BÖLÜM 2 — ZARAR ETMEMEK + SÜREKLI İŞLEM: ÜST SEVİYE MATEMATİK

### 2.1 Hedef Çatışması ve Denge

- **“Zarar etmem”:** Sermayeyi korumak; büyük tek seferlik veya günlük zararları sınırlamak.
- **“Sürekli aldığında işlem yapacak”:** Fırsat geldiğinde (AA/AAA, PassesFilters) alım yapabilmek; aşırı kısıtlamadan dolayı hiç işlem yapamamayı önlemek.

Bu ikisi **çelişkili** değil; **kısıtlar altında beklenen değeri maksimize etmek** ile uyumludur.

---

### 2.2 Matematiksel Çerçeve

**Semboller:**

- \( B_0 \): Başlangıç bakiyesi (USDT)
- \( B_t \): Anlık toplam değer (bakiye + açık pozisyonlar)
- \( N \): Açık pozisyon sayısı, \( N_{\max} \): Maksimum açık pozisyon (örn. 20)
- \( R \): İşlem başına risk (USDT), \( R_i \): \( i \). işlemin riski
- \( \Delta_{\text{day}} \): Günlük gerçekleşen zarar (realized)
- \( L_{\text{day}} \): Günlük zarar limiti (USDT veya \( B_0 \times \ell\% \))
- \( D \): Drawdown (zirveden düşüş), \( D_{\max} \): İzin verilen max drawdown (örn. %15)

**Zarar etmeme kısıtları (sert):**

1. **Günlük zarar limiti:**  
   \( \Delta_{\text{day}} + \text{(açık pozisyonlardaki gerçekleşmemiş zarar)} \le L_{\text{day}} \).  
   Aşılırsa **o gün yeni otomatik alım yapılmaz** (mevcut pozisyonlar yönetilmeye devam eder).

2. **Maksimum drawdown:**  
   \( D = (B_{\text{peak}} - B_t) / B_{\text{peak}} \le D_{\max} \).  
   Aşılırsa: risk modu (yeni alım yok, sadece pozisyon kapatma / trailing).

3. **Pozisyon sayısı:**  
   \( N < N_{\max} \) iken yeni alım açılabilir.

4. **Tek pozisyon riski:**  
   Her işlemde \( R_i \le R \) (nATR’a göre düşürülmüş risk kullanılır).

**Sürekli işlem için (yeterlilik):**

- \( L_{\text{day}} \) çok düşük olmamalı (örn. 500 USDT veya bakiyenin %5’i — mevcut).
- \( N_{\max} \) 0 olmamalı (örn. 20).
- Sinyal kalitesi (sadece AA/AAA + PassesFilters) zaten “sürekli ama filtreli” işlem sağlar; **A reytingi otomatik alıma alınmamalı** (zayıf sinyalle sık alım = zarar riski).

**Özet formül (günlük bütçe):**

\[
\text{RemainingLossBudget} = \max\bigl(0,\; L_{\text{day}} - \Delta_{\text{day}} - \sum_{\text{açık}} \max(0, \text{entryCost}_i - \text{currentValue}_i) \bigr).
\]

Yeni alım öncesi: bu bütçe pozitif ve yeni işlemin olası zararı (\( R_i \)) bütçeyi aşmayacak şekilde tutulmalı.

---

### 2.3 Kelly ve Pozisyon Büyüklüğü (Sürekli Kazanç Hedefi)

- **Kelly:** \( f^* = (b \cdot p - q) / b \), \( b = \text{win/loss oranı} \), \( p = P(\text{win}) \), \( q = 1-p \).
- **Kısıtlı Kelly (OptimalF):** \( f = 0.25 \times f^* \) gibi (zaten TechnicalIndicators’ta var).
- **Pozisyon büyüklüğü:** Risk bazlı — \( \text{quantity} = R_i / (\text{entry} - \text{SL}) \), üst sınır `MaxPositionSizeUsdt / price`.

**Sürekli işlem:** EV > 0 ve PassesFilters olan sinyallerle alım; Kelly/risk tutarı ile hem “zarar etmem” hem “fırsatları kaçırmam” dengelenir.

---

### 2.4 Önerilen “Zarar Etmeme” Akışı (Kontrol Noktaları)

| Sıra | Kontrol | Eylem |
|------|---------|--------|
| 1 | Günlük zarar limiti aşıldı mı? | Evet → Yeni otomatik alım yapma; sadece mevcut pozisyonları yönet (SL/TP, trailing, dump exit). |
| 2 | Drawdown > MaxDrawdownPct? | Evet → Risk modu: yeni alım yok. |
| 3 | Açık pozisyon sayısı ≥ N_max? | Evet → Yeni alım yapma. |
| 4 | Aynı sembolde açık pozisyon var mı? | Evet → Çift alım yapma. |
| 5 | Cooldown (son 60 dk kapanan)? | Evet → Bu sembole alım yapma. |
| 6 | Bakiye yeterli mi? | Hayır → Alım yapma. |
| 7 | PassesFilters + AA/AAA? | Hayır → Otomatik alım yapma. |

Tüm 1–7 geçerse → ExecuteLadderedOrderAsync çağrılabilir.

---

### 2.5 Portfolio API’ye Eklenecek: riskSummary

GetPortfolio yanıtına aşağıdaki blok eklenmesi önerilir (zarar etmeme + sürekli işlem bilgisi için):

```json
"riskSummary": {
  "openPositionCount": 3,
  "maxOpenPositions": 20,
  "canOpenNewPosition": true,
  "todayRealizedLossUsdt": -120.50,
  "unrealizedLossOpenPositionsUsdt": -30.00,
  "dailyLossLimitUsdt": 500,
  "dailyLossLimitPercentOfBalance": 5,
  "isDailyLossLimitExceeded": false,
  "remainingLossBudgetUsdt": 349.50,
  "currentDrawdownPercent": 2.1,
  "maxDrawdownAllowedPercent": 15,
  "isDrawdownLimitExceeded": false
}
```

Hesaplama:

- `todayRealizedLossUsdt`: TradeHistoryService’ten bugünkü kapanan işlemlerin zarar toplamı.
- `unrealizedLossOpenPositionsUsdt`: Açık pozisyonlarda entry cost − current value (sadece negatif olanlar).
- `remainingLossBudgetUsdt`: \( L_{\text{day}} - \Delta_{\text{day}} - \sum \text{unrealized loss} \) (0 altına düşürülmez).
- `currentDrawdownPercent`: \( (B_{\text{peak}} - B_t)/B_{\text{peak}} \times 100 \).

---

## BÖLÜM 3 — DERINLIK (ORDER BOOK) BİLGİSİNDEN ANLIK ANALİZ

### 3.1 Mevcut Kullanım

- **CoinAnalyzer:**  
  - `FetchDataAsync`: depth (OrderBook) çekiliyor (limit 20).  
  - `buyDepth` / `sellDepth`: bid/ask toplam miktar.  
  - `ComputeLiquidityPenalty`: volume24h + bid+ask toplamı ile ceza.  
  - `ApplyExecutionType`: spread % ile MARKET vs LIMIT (OTE Ladder).  
  - Skorlama: `depthScore = clamp((imbalance+1)/2, 0, 1)`; imbalance = bidVol/askVol (ilk 10 seviye).

- **OrderExecutor:**  
  - Emir simülasyonu: `TrySimulateOrderFill` — order book ile slippage ve dolum kontrolü.

- **CoinDataController:**  
  - `ApiOrderBook(symbol, limit)`: ham bids/asks + imbalance.  
  - `ApiFull`: ticker, fiyat, kline, order book, trades tek istekte.

---

### 3.2 Derinlikten Çıkarılabilecek Ek Metrikler (Anlık Analiz)

| Metrik | Formül / Açıklama | Kullanım |
|--------|-------------------|----------|
| **Spread (bps)** | \( (bestAsk - bestBid) / mid \times 10^4 \) | Giriş maliyeti; yüksekse limit tercih. |
| **Imbalance (mevcut)** | \( \sum \text{bid} / \sum \text{ask} \) (ilk N seviye) | Alım/satım baskısı. |
| **Weighted mid** | \( (\sum \text{bidQty}\cdot \text{bidPrice} + \sum \text{askQty}\cdot \text{askPrice}) / (\sum \text{bidQty} + \sum \text{askQty}) \) | Hacim ağırlıklı “adil” fiyat. |
| **Depth slope (bid/ask)** | İlk 5–10 seviyede fiyat–miktar regresyonu | Duvar (wall) tespiti; ani likidite boşluğu. |
| **Order book pressure** | \( (\text{bidVol} - \text{askVol}) / (\text{bidVol} + \text{askVol}) \) ∈ [-1,1] | Anlık yön baskısı. |
| **X% depth (USDT)** | Fiyatın %X uzağındaki bid/ask toplam USDT | Likidite derinliği (örn. %0.5). |
| **Microstructure score** | spread düşük + imbalance yüksek + depth yeterli → yüksek | Giriş/çıkış kalitesi. |

---

### 3.3 Portfolio / Tarama İçin Derinlik Entegrasyonu Önerisi

- **Portfolio taraması (RunPortfolioScanAsync):**  
  Her sembol için zaten CoinAnalyzer çalışıyor; analiz içinde depth kullanılıyor. Ek olarak:
  - Analiz sonucuna (veya ayrı DTO’ya) **depth metrikleri** eklenebilir: `orderBookPressure`, `spreadBps`, `depthScoreUsdt05Pct`.
  - Dump tespitinde: **imbalance ani düşüş** (ör. önceki snapshot’a göre bid/ask oranı çökmesi) ek sinyal olarak kullanılabilir.

- **Anlık pozisyon detayı (modal):**  
  Kullanıcı bir sembole tıkladığında:
  - İsteğe bağlı: `CoinData/Api/OrderBook?symbol=X` veya ApiFull ile derinlik çekilip modal’da “Anlık derinlik: spread X bps, baskı Y” gösterilebilir.

- **Yeni servis (opsiyonel):**  
  `OrderBookAnalyticsService`:  
  - Input: OrderBook.  
  - Output: spread bps, imbalance, pressure, weighted mid, depth USDT (0.5%).  
  - CoinAnalyzer veya Portfolio scan bu çıktıyı kullanır; UI’da da gösterilebilir.

---

### 3.4 Dump Tespitinde Derinlik (Ek Sinyal)

Mevcut `DetectDumpCondition`: skor, rating, RSI, fiyat zararda.  
Ek sinyal (isteğe bağlı):

- **Order book pressure** son 1–2 ölçümde belirgin negatife döndü (alım baskısı çöktü) **ve** fiyat girişin altında → acil çıkış olasılığı artırılabilir (ör. eşik ile birleşik kural).

---

## BÖLÜM 4 — ÜST SEVİYE AKIŞ VE MODÜL PLANI

### 4.1 Genel Akış (Tek Sayfa Özet)

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                        TRADINGBOT PORTFOLIO SİSTEMİ                          │
├─────────────────────────────────────────────────────────────────────────────┤
│  [SCANNER]  →  AA/AAA + PassesFilters  →  TryAutoBuyAsync                    │
│       │              │                           │                           │
│       │              │              ┌────────────┴────────────┐              │
│       │              │              │ Zarar etmeme kontrolleri │              │
│       │              │              │ • Günlük limit          │              │
│       │              │              │ • Drawdown              │              │
│       │              │              │ • N_max, cooldown, bakiye│              │
│       │              │              └────────────┬────────────┘              │
│       │              │                           ▼                           │
│       │              │              ExecuteLadderedOrderAsync                │
│       │              │              → Trade Memory snapshot (ilk emir)       │
│       │              │              → SL/TP hafızada kalır (aşağı çekilmez)   │
│       │              │                                                         │
│  [PORTFOLIO SAYFA]   │  GetPortfolio (2s/15s)                                │
│       │              │  • positions + orders + wallet + stats                  │
│       │              │  • + riskSummary (remainingLossBudget, drawdown, …)    │
│       │              │  • + Trade Memory alanları (initialTP, snapshot…)      │
│       │              │                                                         │
│       │              │  StartPortfolioScan (açık + bekleyen semboller)        │
│       │              │  • ScanSymbolsAsync → CoinAnalyzer (depth dahil)       │
│       │              │  • Dump? → EMERGENCY_DUMP satış                         │
│       │              │  • Snapshot yoksa backfill; varsa ApplySLTPRespectingMem │
│       │              │  • ApplyAnalysisToPendingOrders (kademe limit güncelleme)│
│       │              │                                                         │
│       │              │  [Derinlik] Order book → spread, imbalance, pressure   │
│       │              │  → Analiz skoru + (isteğe) dump sinyali                │
│       └──────────────┴───────────────────────────────────────────────────────│
└─────────────────────────────────────────────────────────────────────────────┘
```

---

### 4.2 Modül Bazlı Yapılacaklar (Özet Tablo)

| Modül | Yapılacak | Öncelik |
|-------|-----------|---------|
| **GetPortfolio API** | positions’a Trade Memory + initialStopLoss; riskSummary ekle | Yüksek |
| **Portfolio.cshtml** | riskSummary göster (kalan zarar bütçesi, drawdown, pozisyon sayısı); Trade Memory alanlarını modal’da göster; win rate çift çarpımı kaldır | Yüksek |
| **CryptoAIService / TryAutoBuyAsync** | Günlük limit + drawdown kontrolü zaten var; remainingLossBudget ile ek güvenlik (isteğe) | Orta |
| **TradingBackgroundService** | Periyodik ProcessPendingLadderOrdersAsync + UpdatePositionsRiskAsync (sayfa kapalıyken de çalışsın) | Kritik |
| **PositionService** | DetectDumpCondition’a (isteğe) order book pressure ek sinyali | Düşük |
| **CoinAnalyzer / Analysis** | Depth metrikleri (pressure, spread bps) analiz veya DTO’ya ekle | Orta |
| **OrderBookAnalyticsService (yeni)** | OrderBook → spread, imbalance, pressure, depth USDT; CoinAnalyzer veya UI’da kullan | Düşük |

---

### 4.3 “Zarar Etmem” + “Sürekli İşlem” Özet

- **Zarar etmem:** Günlük limit, drawdown, pozisyon riski (R_i), SL/TP hafıza, dump exit, trailing.
- **Sürekli işlem:** Sadece AA/AAA + PassesFilters ile alım; N_max ve günlük bütçe aşılmadıkça yeni alım açılır; kademe + risk arka planda periyodik çalışır.
- **Matematik:** EV > 0, Kelly/risk bazlı boyutlama, RemainingLossBudget ve drawdown ile üst sınırlar.

Bu plan, mevcut fazları ve Scanner/Portfolio UI’ı bozmadan genişletilebilir; önce GetPortfolio + riskSummary + Trade Memory alanları ve arka plan risk/ladder döngüsü uygulanırsa hem “zarar etmeme” hem “sürekli işlem” hedefi net bir akışa kavuşur.

**En yüksek kazanç, eksiklikler, daha çok al-sat ve kesin kazanma (ince ayrıntı)** için bkz. [PORTFOLIO_MAKSIMUM_KAZANC_VE_EKSIKLER.md](PORTFOLIO_MAKSIMUM_KAZANC_VE_EKSIKLER.md).
