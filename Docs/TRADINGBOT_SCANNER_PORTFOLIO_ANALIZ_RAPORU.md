# TradingBot / Scanner ve Portfolio — Teknik Analiz ve Kusursuz Algoritma Spesifikasyonu

**Tarih:** 2026-02-07  
**Kapsam:** Scanner, Portfolio, OrderExecutor, PositionService — eksikler, hatalar ve **kusursuz algoritma** hedef tanımı.  
**Hedef:** Algoritmanın tek kaynakta tanımlı, tutarlı, test edilebilir ve hatasız çalışacak şekilde geliştirilmesi.

---

## 1. GENEL MİMARİ ÖZETİ

### 1.1 Veri Akışı

```
MarketScanner.ScanMarketAsync()
    → CoinAnalyzer.AnalyzeAsync(symbol) [her sembol]
    → OnOpportunityFound(analysis) [CryptoAIService]
        → A/AA/AAA ise ExecuteLadderedOrderAsync("demo_user", opp, "BOT_DISCOVERED")
    → OrderExecutor: 1. Market %40, 2–3. Limit %30+%30
    → PositionService.OpenPosition(..., triggerSource)
    → GetPortfolio: UpdateAllPositionPricesAsync, ProcessPendingLadderOrdersAsync, UpdatePositionsRiskAsync (SL/TP)
```

- **Scanner:** Tüm pariteler taranıyor, skor ve InstitutionalRating (AAA/AA/A/B/C) hesaplanıyor.
- **Portfolio:** Sadece kullanıcı sayfayı açıp `/TradingBot/GetPortfolio` çağırdığında fiyat güncellemesi, bekleyen kademe emirlerinin işlenmesi ve SL/TP kontrolü yapılıyor.

---

## 2. SCANNER TARAFINDA TESPİT EDİLEN EKSİKLER VE HATALAR

### 2.1 Otomatik Alım Mantığı ile Filtre Mantığı Uyumsuzluğu (Kritik)

**Dosya:** `MaskAL.Domain.TradingBot\Analysis\CoinAnalyzer.cs` (satır 318)

- **PassesFilters:** Sadece **AAA** ve **AA** için `true`; **A** için her zaman `false`.
- **CryptoAIService** (satır 109): `InstitutionalRating == "A" || "AA" || "AAA"` iken otomatik alım yapılıyor.

**Sonuç:** **A** reytingli coinler analiz tarafından “filtreyi geçmedi” kabul ediliyor ama buna rağmen otomatik alım yapılıyor. Zayıf sinyallerle sık alım, zarar artışına katkı eder.

**Öneri:** Otomatik alımı **sadece AA ve AAA** ile sınırlayın; **A** ile otomatik alım yapmayın.

### 2.2 IsAboveCloud Hiç Set Edilmiyor

**Dosya:** `CoinAnalyzer.cs` — **Kullanım:** `CalculateRating` içinde AAA için `a.IsAboveCloud && smcConfirmed` şartı var. **Durum:** `AnalyzeAsync` içinde `IsAboveCloud` hiç atanmıyor; varsayılan `false`. Ichimoku ana analiz objesine yazılmıyor; AAA pratikte neredeyse hiç verilmiyor.

**Öneri:** `AnalyzeAsync` içinde, 1h klines ile Ichimoku hesaplandıktan sonra:  
`analysis.IsAboveCloud = analysis.CurrentPrice > Math.Max(ichi.senkouA, ichi.senkouB);`

### 2.3 InstitutionalRating (AAA/AA/A) Kriterleri

**Dosya:** `CoinAnalyzer.cs`, `CalculateRating`

- **AAA:** Score ≥ 85, R2 ≥ 0.75, ExpectedValue > 0, IsAboveCloud, AuditLog’da "BOS_BULLISH".
- **AA:** Score ≥ 75, R2 ≥ 0.60 (EV kontrolü yok).
- **A:** Score ≥ 65 (R2 ve EV kontrolü yok).

**Eksikler:** A çok gevşek; AA için EV > 0 zorunluluğu yok. **Öneri:** A için R2 ≥ 0.50 ve ExpectedValue > 0; AA için ExpectedValue > 0 ekleyin.

### 2.4 Stop Loss / Take Profit Formülleri

**Dosya:** `CoinAnalyzer.cs` (satır 99–116). k1 düşük volatilitede 1.5 → çok dar stop; sabit 100 USDT risk ile bazı çiftlerde aşırı miktar. **Öneri:** k1 alt sınır 1.8; TP/SL oranı en az 1.5–2.0; risk tutarını config’e alın, max pozisyon tavanı koyun.

### 2.5 WhaleTransfers ve SentimentScore Placeholder

**Dosya:** `CoinAnalyzer.cs` (satır 181–182). Random değer skor ve gerekçelere karışıyor. **Öneri:** 0 veya sabit nötr değer; skorlama ve alım kararından çıkarın.

---

## 3. ORDER EXECUTOR VE KADEME MANTIĞI

### 3.1 Kademe Limit Fiyatları Sabit Yüzde

Kademe 2: `CurrentPrice * 0.995`, Kademe 3: `CurrentPrice * 0.985`. Volatilite dikkate alınmıyor; gap’te limit dolmadan geçilebilir. **Öneri:** ATR ile ilişkilendirin (örn. -0.5*ATR, -1.0*ATR).

### 3.2 Bekleyen Kademe Emirlerinin Sadece GetPortfolio’da İşlenmesi

`ProcessPendingLadderOrdersAsync()` yalnızca GetPortfolio çağrıldığında çalışıyor; arka planda periyodik job yok. **Öneri:** CryptoAIService veya ayrı background job ile periyodik (15–30 sn) çağrı.

### 3.3 Kademe Dolumunda SL/TP Eksikliği

Mevcut pozisyona eklemede SL/TP güncellenmiyor; yeni pozisyonda OpenPosition(..., 0, 0) ile SL=0, TP=0 açılıyor. **Öneri:** Kademe dolumunda ortalama fiyata göre SL/TP yeniden hesaplansın; yeni pozisyonda asla 0/0 ile açılmasın.

---

## 4. POSITION SERVICE VE RİSK YÖNETİMİ

### 4.1 Trailing Stop’un Orijinal SL’i Ezmesi

Fiyat zirve yapınca `pos.StopLoss = price * 0.985` atanıyor; orijinal ATR stop kayboluyor. **Öneri:** InitialStopLoss tutulsun; trailing sadece stop’u yukarı çeksin: `pos.StopLoss = Max(newStop, InitialStopLoss)`. Trailing’i kâr eşiğinden sonra devreye alın.

### 4.2 SL/TP Kontrolünün Sadece GetPortfolio’da Çalışması

Sayfa açık değilken SL/TP tetiklenmiyor. **Öneri:** Risk kontrolünü periyodik arka plan görevine taşıyın.

---

## 5. PORTFOLIO TARAFINDA TESPİT EDİLEN SORUNLAR

### 5.1 Win Rate’in Yanlış Gösterilmesi (2886% Hatası)

Backend WinRate’i zaten 0–100 gönderiyor; frontend bir kez daha * 100 yapıyor. **Düzeltme:**  
`document.getElementById('valWinRate').innerText = (stats.winRate != null ? Number(stats.winRate).toFixed(1) : 0) + '%';`

### 5.2 İki Farklı Kâr/Zarar Metriğinin Açıklanmaması

“Toplam Kar/Zarar” = açık pozisyonlar (unrealized); “Net getiri” = kapanan işlemler (realized). Arayüzde bu ayrım açıklanmalı.

### 5.3 Scanner Tetiklenen vs Manuel/Bot Ayrımı

“Manuel / Bot (N)” sekmesi veya filtre ekleyin; `triggerSource !== 'BOT_DISCOVERED'` ile listelensin.

---

## 6. ALGORİTMA VE STRATEJİ EKSİKLERİ ÖZETİ (TABLO)

| # | Eksik / Hata | Etki | Öncelik |
|---|----------------------|------|---------|
| 1 | A reytingi ile otomatik alım; PassesFilters sadece AA/AAA | Zayıf sinyallerle sık alım | Kritik |
| 2 | IsAboveCloud hiç set edilmiyor | AAA anlamsız | Yüksek |
| 3 | A reytinginde R2/EV kontrolü yok | Düşük kalite alım | Yüksek |
| 4 | Dar stop, sabit 100 USDT risk | Sık stop, aşırı pozisyon | Yüksek |
| 5 | Whale/Sentiment rastgele | Skor güvenilmez | Orta |
| 6 | Kademe 2/3 sabit %0.5 / %1.5 | Volatiliteye uyumsuz | Orta |
| 7 | Ladder ve risk sadece GetPortfolio’da | Kademe dolmuyor, risk gecikmeli | Kritik |
| 8 | Kademe dolumunda SL/TP yok | Korumasız veya yanlış SL/TP | Yüksek |
| 9 | Trailing stop orijinal SL’i eziyor | Erken stop | Orta |
| 10 | Win Rate frontend’de * 100 | 2886% hatası | Düşük |

---

## 7. TEKNİK STRATEJİ ÖNERİLERİ (KARA GEÇMEK İÇİN)

- **Sinyal:** Otomatik alım sadece AA ve AAA; IsAboveCloud set; AA için EV > 0, A için R2 ve EV.
- **Stop/Hedef:** k1 min 1.8; TP/SL oranı min 1.5–2.0; trailing orijinal SL’i ezmesin.
- **Pozisyon:** Risk tutarı config; kademe fiyatları ATR bazlı; max pozisyon tavanı.
- **Altyapı:** Periyodik ProcessPendingLadderOrdersAsync + UpdatePositionsRiskAsync; kademe dolumunda SL/TP set/güncelleme; 0/0 ile pozisyon açılmasın.
- **Placeholder:** WhaleTransfers ve SentimentScore skor/alım kararından çıkarılsın.

---

## 8. SONUÇ (ÖZET)

- **Zarar nedenleri:** A ile filtreyi geçmemiş sinyallerin alınması, dar stop, kademe/SL/TP’nin sadece sayfa açıkken çalışması, kademe dolumunda SL/TP eksikliği.
- **Veri:** “Toplam Kar/Zarar” (açık) ile “Net getiri” (kapanan) ayrımı doğru; arayüzde açıklanmalı.
- **Win Rate:** Frontend’de ek * 100 kaldırılmalı.

---

## BÖLÜM A — MEVCUT DURUM VE SORUNLAR (ÖZET)

### A.1 Genel Mimari ve Veri Akışı

```
MarketScanner.ScanMarketAsync()
    → CoinAnalyzer.AnalyzeAsync(symbol) [her sembol]
    → OnOpportunityFound(analysis) [CryptoAIService]
        → A/AA/AAA ise ExecuteLadderedOrderAsync("demo_user", opp, "BOT_DISCOVERED")
    → OrderExecutor: Kademe 1 Market %40, Kademe 2–3 Limit %30+%30
    → PositionService.OpenPosition(..., triggerSource)
    → GetPortfolio: UpdateAllPositionPricesAsync, ProcessPendingLadderOrdersAsync, UpdatePositionsRiskAsync (SL/TP)
```

**Mevcut kısıt:** Risk ve kademe mantığı **sadece GetPortfolio** çağrıldığında çalışıyor; sayfa açık değilken SL/TP ve kademe dolumu uygulanmıyor.

---

### A.2 Tespit Edilen Eksikler ve Hatalar (Özet)

| # | Eksik / Hata | Etki | Öncelik |
|---|----------------------|------|---------|
| 1 | A reytingi ile otomatik alım; PassesFilters sadece AA/AAA | Zayıf sinyallerle sık alım, zarar | Kritik |
| 2 | IsAboveCloud hiç set edilmiyor | AAA anlamsız | Yüksek |
| 3 | A reytinginde R2/EV kontrolü yok | Düşük kalite alım | Yüksek |
| 4 | Dar stop (1.5 ATR), sabit 100 USDT risk | Sık stop, aşırı pozisyon | Yüksek |
| 5 | Whale/Sentiment rastgele | Skor güvenilmez | Orta |
| 6 | Kademe 2/3 sabit %0.5 / %1.5 | Volatiliteye uyumsuz | Orta |
| 7 | Ladder ve SL/TP sadece GetPortfolio’da | Kademe dolmuyor, risk gecikmeli | Kritik |
| 8 | Kademe dolumunda SL/TP atanmıyor / güncellenmiyor | Korumasız veya yanlış SL/TP | Yüksek |
| 9 | Trailing stop orijinal SL’i eziyor | Erken stop | Orta |
| 10 | Win Rate frontend’de 100 ile çarpılıyor | 2886% hatası | Düşük |

Detaylı açıklamalar ve dosya/satır referansları aşağıdaki ilgili bölümlerde verilmiştir.

---

## BÖLÜM B — KUSURSUZ ALGORİTMA SPESİFİKASYONU

Bu bölüm, sistemin **hedef (kusursuz) davranışını** tek bir referans doküman olarak tanımlar. Tüm kod değişiklikleri bu spesifikasyona göre yapılmalıdır.

### B.1 Sabitler ve Konfigürasyon (Tek Kaynak)

Aşağıdaki değerler config veya sabit sınıfında toplanmalı; kod içinde dağınık magic number kalmamalı.

| Parametre | Önerilen değer | Açıklama |
|-----------|-----------------|----------|
| `MIN_SCORE_AAA` | 85 | AAA için minimum skor |
| `MIN_R2_AAA` | 0.75m | AAA için minimum R² |
| `MIN_SCORE_AA` | 75 | AA için minimum skor |
| `MIN_R2_AA` | 0.60m | AA için minimum R² |
| `MIN_SCORE_A` | 70 | A için minimum skor (otomatik alımda kullanılırsa) |
| `MIN_R2_A` | 0.50m | A için minimum R² |
| `AUTO_BUY_RATINGS` | ["AA", "AAA"] | Otomatik alım yapılacak reytingler (A dahil edilmemeli) |
| `K1_MIN` | 1.8m | Stop loss ATR çarpanı alt sınırı (dar stop önleme) |
| `K1_LOW_VOL` | 1.8m | Düşük volatilite SL çarpanı (1.5 yerine) |
| `K1_NORMAL` | 2.0m | Normal volatilite SL çarpanı |
| `K1_HIGH_VOL` | 2.5m | Yüksek volatilite SL çarpanı |
| `MIN_REWARD_RISK_RATIO` | 1.5m | TP/SL oranı alt sınırı (k2/k1 ≥ bu değer) |
| `RISK_PER_TRADE_USDT` | 100m | İşlem başına risk (USDT); config’e taşınmalı |
| `MAX_POSITION_SIZE_USDT` | 2000m | Sembol başına maksimum pozisyon büyüklüğü (isteğe bağlı) |
| `LADDER_STAGE2_ATR_MULT` | 0.5m | Kademe 2 limit: giriş - (bu * ATR) |
| `LADDER_STAGE3_ATR_MULT` | 1.0m | Kademe 3 limit: giriş - (bu * ATR) |
| `TRAILING_ACTIVATION_PERCENT` | 1.0m | Trailing stop’un devreye girmesi için min kâr % (girişe göre) |
| `TRAILING_PERCENT_BELOW_PEAK` | 1.5m | Zirveden % aşağı trailing mesafesi |
| `BACKGROUND_RISK_INTERVAL_SEC` | 20 | Arka plan risk/kademe kontrolü aralığı (saniye) |

---

### B.2 Sinyal ve Otomatik Alım Algoritması (Kusursuz)

**Adım 1 — Analiz (CoinAnalyzer)**

1. Veri: ticker, klines 1m/5m/1h/4h, orderbook. Fail ise `null` dön.
2. Skor: Mevcut ensemble (1m/5m/1h/4h geometric mean); R2, ZScore, RegressionSlope, ATR hesapla.
3. **Ichimoku:** `k1h` ile `CalculateIchimoku` çağır.
   - **IsAboveCloud:** `CurrentPrice > Max(senkouA, senkouB)` atanmalı (şu an atanmıyor — düzeltme şart).
4. **SL/TP:**
   - `bbWidth = (upper - lower) / middle` (Bollinger).
   - `k1 = LOW_VOL 1.8 | NORMAL 2.0 | HIGH_VOL 2.5`; **k1 = Max(k1, K1_MIN)**.
   - `k2` aynı rejime göre 2.0 / 3.0 / 4.0; **k2 = Max(k2, k1 * MIN_REWARD_RISK_RATIO)**.
   - `StopLoss = CurrentPrice - k1 * ATR`, `TakeProfit = CurrentPrice + k2 * ATR`.
   - StopLoss ≤ 0 veya TakeProfit ≤ 0 ise bu sembol için otomatik alım yapılmamalı (veya ATR/fiyat kontrolü).
5. **ExpectedValue:** `(pWin * rewardPerUnit) - (pLose * riskPerUnit)`; pWin = Score/100.
6. **InstitutionalRating (CalculateRating):**
   - AAA: Score ≥ MIN_SCORE_AAA, R2 ≥ MIN_R2_AAA, ExpectedValue > 0, **IsAboveCloud == true**, AuditLog’da "BOS_BULLISH".
   - AA: Score ≥ MIN_SCORE_AA, R2 ≥ MIN_R2_AA, **ExpectedValue > 0** (eklenmeli).
   - A: Score ≥ MIN_SCORE_A, **R2 ≥ MIN_R2_A**, **ExpectedValue > 0** (eklenmeli).
   - B: Score ≥ 50; diğerleri C.
7. **PassesFilters:** Sadece **otomatik alım yapılacak reytingler** için true olmalı. Öneri: `PassesFilters = (InstitutionalRating == "AA" || InstitutionalRating == "AAA") && ExpectedValue > 0 && R2 >= MIN_R2_AA`.
8. **WhaleTransfers / SentimentScore:** Skorlama ve alım kararında kullanılmamalı; 0 veya sabit nötr değer (Random kaldırılmalı).
9. **RecommendedQuantity:** `min(RISK_PER_TRADE_USDT / riskPerUnit, MAX_POSITION_SIZE_USDT / CurrentPrice)` gibi bir üst sınır konmalı.

**Adım 2 — Otomatik Alım Kararı (CryptoAIService)**

1. Sadece **AUTO_BUY_RATINGS** içindeki reytingler için alım yapılır. Öneri: **["AA", "AAA"]**; A dahil edilmemeli.
2. **Zaten açık pozisyon kontrolü:** `GetPositionBySymbol("demo_user", symbol) != null` ise **alım yapma** (çift alım engeli).
3. **PassesFilters:** İsteğe bağlı ek güvenlik: `opp.PassesFilters == true` ise devam et (otomatik alım ile filtre tek kaynakta hizalanmış olur).

**Özet kural:** Otomatik alım **yalnızca** AA veya AAA **ve** aynı sembolde açık pozisyon yok **ve** (isteğe bağlı) PassesFilters true ise yapılır.

---

### B.3 Kademe (Ladder) Algoritması (Kusursuz)

**Açılış (ExecuteLadderedOrderAsync)**

1. Kademe 1: Market, miktar = `RecommendedQuantity * 0.4m`. Başarısızsa `null` dön.
2. Pozisyon bulunur; **SL/TP atanır:** `pos.StopLoss = analysis.StopLoss`, `pos.TakeProfit = analysis.TakeProfit` (ikisi de > 0 olmalı).
3. Kademe 2 limit fiyat: **`entryPrice - LADDER_STAGE2_ATR_MULT * ATR`** (sabit %0.5 yerine ATR bazlı). Fiyat ≤ 0 ise `entryPrice * 0.995` fallback.
4. Kademe 3 limit fiyat: **`entryPrice - LADDER_STAGE3_ATR_MULT * ATR`**. Fallback `entryPrice * 0.985`.
5. Order nesnelerine `LimitPrice` bu fiyatlarla set edilir; `CreatedAt` kaydedilir.

**Kademe dolumu (ProcessPendingLadderOrdersAsync)**

1. Tüm PENDING + LIMIT emirler için anlık fiyat alınır.
2. BUY için `currentPrice <= order.LimitPrice` ise emir FILLED kabul edilir.
3. **Pozisyon varsa:** Miktar ve ortalama fiyat güncellenir. **SL/TP güncellemesi zorunlu:**
   - Yeni ortalama giriş: `avgEntry = (pos.Quantity * pos.EntryPrice + order.Quantity * currentPrice) / (pos.Quantity + order.Quantity)`.
   - Aynı sembol için “son analiz” veya saklanan ATR yoksa: Varsayılan `k1=2.0`, `k2=3.0` ile `newSL = avgEntry - k1*ATR`, `newTP = avgEntry + k2*ATR`. ATR için güncel kline çekilebilir veya pozisyon açılışında saklanan ATR kullanılabilir.
   - **Pozisyon yoksa (kademe 2/3 önce dolmuşsa):** `OpenPosition(..., newSL, newTP)` ile açılmalı; **asla (0, 0) ile açılmamalı.** newSL/newTP yukarıdaki varsayılan formülle hesaplanır.

**Arka plan çalışması**

- **ProcessPendingLadderOrdersAsync** ve **UpdatePositionsRiskAsync** GetPortfolio’dan bağımsız, **periyodik** (örn. her 20 saniye) çağrılmalıdır (CryptoAIService veya ayrı BackgroundService).

---

### B.4 Risk Yönetimi (SL/TP ve Trailing) — Kusursuz

**UpdatePositionsRiskAsync (her pozisyon için)**

1. Güncel fiyat alınır; `UpdatePositionPrice` ile PnL güncellenir.
2. **Stop Loss:** `pos.StopLoss > 0 && price <= pos.StopLoss` → onTrigger(pos, "STOP_LOSS"); sonraki pozisyona geç.
3. **Take Profit:** `pos.TakeProfit > 0 && price >= pos.TakeProfit` → onTrigger(pos, "TAKE_PROFIT"); sonraki pozisyona geç.
4. **Trailing Stop (sadece kâr eşiğinden sonra):**
   - `unrealizedPercent = (price - entry) / entry * 100`.
   - Trailing sadece `unrealizedPercent >= TRAILING_ACTIVATION_PERCENT` ise uygulanır.
   - `price > LastPeakPrice` ise `LastPeakPrice = price`.
   - `newStop = price * (1 - TRAILING_PERCENT_BELOW_PEAK/100)`.
   - **Orijinal SL’i ezmemek:** Pozisyonda `InitialStopLoss` tutulmalı (açılışta atanır). `pos.StopLoss = Max(newStop, pos.InitialStopLoss)` — böylece trailing sadece stop’u yukarı çeker, aşağı indirmez.

**Position modeli**

- `InitialStopLoss` alanı eklenmeli; `OpenPosition` ve kademe dolumunda SL atanırken hem `StopLoss` hem `InitialStopLoss` set edilir. Trailing sadece `StopLoss`’u günceller ve `Max(newStop, InitialStopLoss)` kullanır.

---

### B.5 Portfolio Gösterimi (Kusursuz)

1. **Win Rate:** Backend 0–100 aralığında yüzde gönderiyor. Frontend’de **ek 100 çarpılmamalı:** `(stats.winRate != null ? Number(stats.winRate).toFixed(1) : 0) + '%'`.
2. **Toplam Kar/Zarar:** Açık pozisyonların unrealized toplamı; altında “Açık pozisyonlar (henüz satılmadı)” açıklaması olmalı.
3. **Net getiri:** Kapanan işlemlerin realized toplamı; yanında “Sadece kapanan işlemler” açıklaması olmalı.
4. **Scanner dışı pozisyonlar:** “Manuel / Bot (N)” sekmesi veya filtre; `triggerSource !== 'BOT_DISCOVERED'` ile listelenir.

---

## BÖLÜM C — DETAYLI EKSİK/HATA AÇIKLAMALARI VE KOD SEVİYESİ ÖNERİLER

### C.1 Otomatik Alım vs Filtre Uyumsuzluğu (Kritik)

**Dosya:** `CoinAnalyzer.cs` (GenerateRationale, satır 318), `CryptoAIService.cs` (satır 109).

**Mevcut:** PassesFilters yalnızca AA/AAA için true; CryptoAIService A/AA/AAA’da alım yapıyor.

**Kusursuz davranış:** Otomatik alım sadece **AA ve AAA**. CryptoAIService’te koşul:  
`(opp.InstitutionalRating == "AA" || opp.InstitutionalRating == "AAA") && existingPosition == null`.  
A reytingi otomatik alımda **kullanılmaz**. PassesFilters da aynı kurala göre:  
`PassesFilters = (InstitutionalRating == "AA" || InstitutionalRating == "AAA") && ExpectedValue > 0 && R2 >= 0.60m`.

---

### C.2 IsAboveCloud Set Edilmiyor

**Dosya:** `CoinAnalyzer.cs`, `AnalyzeAsync` içinde Ichimoku hesaplandıktan sonra.

**Eklenecek (örnek):** 1h klines ile Ichimoku hesapla (mevcut CalculateSubScore’da kullanılan ayrı bir çağrı değil, ana analiz akışında):

```csharp
var ichi = TechnicalIndicators.CalculateIchimoku(k1h);
analysis.IsAboveCloud = analysis.CurrentPrice > Math.Max(ichi.senkouA, ichi.senkouB);
```

Ichimoku zaten k1h ile hesaplanıyorsa, aynı sonucu `analysis` objesine yazmak yeterli.

---

### C.3 InstitutionalRating Kriterleri (Sıkılaştırma)

**Dosya:** `CoinAnalyzer.cs`, `CalculateRating`.

**Önerilen mantık (pseudo):**

- AAA: Score ≥ 85, R2 ≥ 0.75, ExpectedValue > 0, IsAboveCloud == true, AuditLog.Contains("BOS_BULLISH").
- AA: Score ≥ 75, R2 ≥ 0.60, **ExpectedValue > 0**.
- A: Score ≥ 70, **R2 ≥ 0.50**, **ExpectedValue > 0** (A otomatik alımda kullanılmayacaksa sadece listeleme için).
- B: Score ≥ 50; aksi halde C.

---

### C.4 Stop Loss / Take Profit Formülleri

**Dosya:** `CoinAnalyzer.cs` (satır 99–116).

**Değişiklikler:**

- `k1` için alt sınır: `k1 = Math.Max(1.8m, k1)` (düşük volatilitede 1.5 kullanılmamalı; en az 1.8).
- `k2` için: `k2 = Math.Max(k2, k1 * 1.5m)` (TP/SL oranı en az 1.5).
- RecommendedQuantity: `quantity = Math.Min(cashToRisk / riskPerUnit, MAX_POSITION_SIZE_USDT / CurrentPrice)` gibi bir üst sınır (MAX_POSITION_SIZE_USDT config’ten).

---

### C.5 WhaleTransfers ve SentimentScore

**Dosya:** `CoinAnalyzer.cs` (satır 181–182).

**Değişiklik:** Random atama kaldırılır; skorlama ve alım kararında kullanılmıyorsa 0 atanabilir:

```csharp
analysis.WhaleTransfers = 0;
analysis.SentimentScore = 0m;
```

Rationale’da “On-Chain Balina” gibi ifadeler başka veriye (örn. hacim anomalisi) bağlanmalı veya bu ifade bu alanlara bağlı kalmamalı.

---

### C.6 Kademe Limit Fiyatları (ATR Bazlı)

**Dosya:** `OrderExecutor.cs`, `ExecuteLadderedOrderAsync`.

**Mevcut:** price2 = CurrentPrice * 0.995, price3 = CurrentPrice * 0.985.

**Önerilen:** analysis.ATR kullanılır (AnalyzeAsync’te hesaplanıyor).  
`price2 = analysis.CurrentPrice - 0.5m * analysis.ATR`;  
`price3 = analysis.CurrentPrice - 1.0m * analysis.ATR`.  
Fiyat ≤ 0 veya makul değilse fallback: `CurrentPrice * 0.995` ve `CurrentPrice * 0.985`.

---

### C.7 Arka Plan Görevi (Ladder + Risk)

**Yer:** CryptoAIService veya yeni bir `TradingBackgroundService`.

**Mantık:** Periyodik timer (örn. 20 saniye):

1. `ProcessPendingLadderOrdersAsync()`.
2. `UpdateAllPositionPricesAsync(userId)`.
3. `UpdatePositionsRiskAsync(userId, (pos, trigger) => ExecuteMarketOrderAsync(..., null, trigger))`.

GetPortfolio bu çağrıları yapmaya devam edebilir (anlık güncel veri); ancak **tek tetikleyici** GetPortfolio olmamalı.

---

### C.8 Kademe Dolumunda SL/TP

**Dosya:** `OrderExecutor.cs`, `ProcessPendingLadderOrdersAsync`.

**Pozisyon varsa:** Ortalama fiyat güncellendikten sonra bu pozisyon için SL/TP yeniden hesaplanır. ATR: Order veya Position’da saklanmıyorsa, sembol için anlık ATR hesaplanabilir (GetKlines + CalculateATR) veya basit varsayılan: `atr = pos.EntryPrice * 0.02m` gibi. Tercihen açılışta ATR pozisyona veya order’a yazılır.

**Yeni pozisyon (kademe 2/3 ilk dolan):** `OpenPosition(..., rationale, newSL, newTP, "BOT_DISCOVERED")` ile açılır; newSL ve newTP yukarıdaki varsayılan formülle (avgEntry ± k1*ATR, k2*ATR) hesaplanır. **Asla (0, 0) ile açılmaz.**

---

### C.9 Trailing Stop ve InitialStopLoss

**Dosya:** `PositionService.cs`, `UpdatePositionsRiskAsync`; `Position.cs` (model).

**Model:** `InitialStopLoss` eklenir; açılışta ve kademe güncellemesinde `StopLoss` ile aynı değer atanır.

**Trailing:** Sadece `unrealizedPercent >= 1.0` (veya TRAILING_ACTIVATION_PERCENT) iken uygulanır.  
`newStop = price * (1 - 0.015m)`.  
`pos.StopLoss = Math.Max(newStop, pos.InitialStopLoss)` — böylece orijinal stop’un altına inilmez.

---

### C.10 Win Rate Gösterimi

**Dosya:** `Portfolio.cshtml` (renderStats veya ilgili satır).

**Değişiklik:** `(stats.winRate * 100).toFixed(1)` → `(stats.winRate != null ? Number(stats.winRate).toFixed(1) : 0)` (backend zaten 0–100 gönderiyorsa çarpma yok).

---

## BÖLÜM D — UYGULAMA SIRASI VE KABUL KRİTERLERİ

### D.1 Önerilen Uygulama Sırası

1. **Win Rate düzeltmesi** (frontend) — hızlı, görünür.
2. **Otomatik alımı sadece AA/AAA** (CryptoAIService) + **PassesFilters hizalama** (CoinAnalyzer).
3. **IsAboveCloud atama** (CoinAnalyzer).
4. **CalculateRating sıkılaştırma** (AA için EV > 0; A için R2 ve EV).
5. **SL/TP formülleri** (k1 min 1.8, k2/k1 min 1.5, RecommendedQuantity tavan).
6. **WhaleTransfers/SentimentScore** 0 veya nötr.
7. **Position.InitialStopLoss** + trailing mantığı (PositionService).
8. **Kademe limit fiyatları ATR bazlı** (OrderExecutor).
9. **Kademe dolumunda SL/TP atama/güncelleme** (ProcessPendingLadderOrdersAsync).
10. **Arka plan görevi** (ProcessPendingLadderOrdersAsync + UpdatePositionsRiskAsync periyodik).
11. **Portfolio metrik açıklamaları** ve “Manuel / Bot” sekmesi.

### D.2 Kusursuzluk Kabul Kriterleri

- Hiçbir açık pozisyon **SL=0 ve TP=0** ile oluşturulmuyor.
- Otomatik alım **yalnızca** AA veya AAA reytingi ile yapılıyor; A ile otomatik alım yok.
- Aynı sembolde zaten açık pozisyon varken tekrar otomatik alım yapılmıyor.
- Win Rate arayüzde 0–100 aralığında doğru gösteriliyor.
- Kademe 2/3 dolumu ve SL/TP tetiklemesi, sayfa açık olmasa bile periyodik job ile çalışıyor.
- Trailing stop, orijinal stop’u aşağı çekmiyor; sadece kâr eşiğinden sonra devreye giriyor.
- PassesFilters ile otomatik alım kriteri tek mantıkla uyumlu (AA/AAA + EV > 0 + gerekirse R2).

---

## BÖLÜM E — ÖZET TABLOLAR

### E.1 Dosya Bazlı Değişiklik Özeti

| Dosya | Yapılacaklar |
|-------|----------------|
| CoinAnalyzer.cs | IsAboveCloud set; CalculateRating sıkılaştırma; PassesFilters AA/AAA; k1 min 1.8, k2/k1 min 1.5; Whale/Sentiment 0; RecommendedQuantity tavan |
| CryptoAIService.cs | Otomatik alım sadece AA/AAA; periyodik ProcessPendingLadderOrdersAsync + UpdatePositionsRiskAsync |
| OrderExecutor.cs | Kademe 2/3 ATR bazlı fiyat; ProcessPendingLadderOrdersAsync’te SL/TP atama/güncelleme; yeni pozisyonda 0/0 yok |
| PositionService.cs | InitialStopLoss; trailing sadece kâr eşiğinden sonra ve StopLoss = Max(newStop, InitialStopLoss) |
| Position.cs | InitialStopLoss property |
| TradingBotController.cs | GetPortfolio’da mevcut çağrılar kalabilir; arka plan ayrı çalışır |
| Portfolio.cshtml | Win Rate gösterimi düzeltme; Toplam K/Z ve Net getiri açıklamaları; Manuel/Bot sekmesi |

### E.2 Algoritma Akış Özeti (Kusursuz)

1. **Sinyal:** Skor, R2, EV, Ichimoku (IsAboveCloud), SMC/FVG → Rating (AAA/AA/A/B/C).
2. **Otomatik alım:** Sadece AA veya AAA + aynı sembolde pozisyon yok → LadderedOrder (K1 market, K2/K3 limit ATR bazlı).
3. **Pozisyon:** Açılışta SL/TP > 0 atanır; InitialStopLoss = StopLoss.
4. **Arka plan (periyodik):** Limit emirleri kontrol → dolanlar için miktar/ortalama giriş + SL/TP güncelleme veya yeni pozisyon SL/TP ile açma; tüm açık pozisyonlar için fiyat güncelleme → SL/TP/trailing kontrolü → tetiklenenler satış.
5. **Trailing:** Sadece kâr % ≥ eşik; StopLoss = Max(yeni trailing stop, InitialStopLoss).

---

## BÖLÜM F — KAR ODAKLI ALGORİTMA GELİŞTİRMELERİ

Bu bölüm, **kar etmek** için algoritmanın nasıl daha da geliştirilebileceğini somut kurallar ve parametrelerle tanımlar. Bölüm B uygulandıktan sonra bu ek kurallar getiriyi artırır.

### F.1 Giriş Kalitesi (Daha Az İşlem, Daha Yüksek Kalite)

**Hedef:** Zayıf sinyalleri elemek; sadece yüksek olasılıklı fırsatlarda pozisyon açmak.

| Kural | Açıklama | Parametre / Uygulama |
|-------|----------|------------------------|
| **Çok zaman dilimi uyumu** | 1h ve 4h skorları aynı yönde olsun (ikisi de yukarı trend). | `Score1h >= 65 && Score4h >= 65 && RegressionSlope (1h) > 0`. AAA/AA verirken 4h slope da pozitif kontrolü eklenebilir. |
| **Hacim onayı** | Son mumlarda hacim ortalamanın üzerinde olsun (güçlü hareket). | `recentVolume / avgVolume >= 1.2` (ör. son 5 mum ort. / 20 mum ort.). Bu şart sağlanmazsa otomatik alım yapılmasın veya sadece AAA’ya izin verilsin. |
| **R2 eşiği** | Trend ne kadar “düzgün” (regresyon güvenilir). | AA için `R2 >= 0.65`, AAA için `R2 >= 0.78` (mevcut 0.60/0.75’ten sıkı). |
| **Z-Score filtresi** | Aşırı tepede alım yapmamak. | `ZScore < 2.0` (fiyat 2 standart sapmanın üzerinde değilse; aşırı alım bölgesi sınırı). |

**Uygulama:** CoinAnalyzer’da rating ve PassesFilters hesaplanırken yukarıdaki koşullar eklenir; CryptoAIService aynı filtreleri kullanır (tek kaynak).

---

### F.2 Çıkış ve Kâr Kilitleme (Daha Fazla Gerçekleşen Kâr)

**Hedef:** Kârı erken dağıtmamak ama bir kısmını garanti altına almak; trailing ile kalanı büyütmek.

| Kural | Açıklama | Parametre / Uygulama |
|-------|----------|------------------------|
| **Kademeli kâr al (partial TP)** | Tek TP yerine iki hedef: birinci hedefte pozisyonun %40–50’si satılsın, kalan için trailing. | TP1 = Entry + 1.0 * ATR (veya mevcut TP’nin %50’si); TP2 = mevcut TP. Fiyat TP1’e gelince miktarın yarısı satılır, SL kalan pozisyon için break-even veya Entry + 0.5*ATR’ye çekilir. |
| **Break-even zamanlı** | Belirli süre sonra kârda ise stop’u en az girişe taşı. | Pozisyon açıldıktan 30–60 dakika sonra `unrealizedPercent > 0.5` ise `InitialStopLoss = Max(InitialStopLoss, EntryPrice)` (veya `StopLoss = EntryPrice`). Böylece zarar riski azalır. |
| **Trailing tetikleme eşiği** | Trailing çok erken devreye girmesin (gürültüde kapanmasın). | `TRAILING_ACTIVATION_PERCENT = 1.5` veya 2.0 (mevcut 1.0 yerine). Yani en az %1.5–2 kârda iken trailing devreye girsin. |
| **TP/SL oranı** | Her işlemde risk başına kâr hedefi yüksek olsun. | `MIN_REWARD_RISK_RATIO = 2.0` (mevcut 1.5 yerine). k2 = Max(k2, k1 * 2.0). |

**Uygulama:** PositionService’te TP1/TP2 veya “partial close” mantığı eklenebilir; veya ilk aşamada sadece TP/SL oranı ve trailing eşiği sıkılaştırılır.

---

### F.3 Pozisyon ve Sermaye Yönetimi (Risk Başına Karşılık)

**Hedef:** Tek işlemin portföyü sarsmaması; kazanan işlemlerden daha fazla pay almak.

| Kural | Açıklama | Parametre / Uygulama |
|-------|----------|------------------------|
| **Maksimum eşzamanlı pozisyon** | Aynı anda çok fazla sembol açılmasın; likidite ve takip kolay olsun. | Örn. en fazla 15–20 açık pozisyon. Yeni AA/AAA sinyali geldiğinde açık pozisyon sayısı >= 20 ise otomatik alım yapılmasın (veya en zayıf pozisyon kapatılıp yeni açılsın — daha karmaşık). |
| **Sembol başına tek pozisyon** | Aynı coinde çift pozisyon zaten yok (mevcut); aynı coin farklı parite (BTC/TRY ve BTC/USDT) ise toplam risk sınırı. | Aynı base asset (örn. BTC) için toplam risk veya toplam pozisyon değeri tavanı (örn. 3000 USDT). |
| **Risk başına tutar** | Volatil yapılarda daha az risk. | `riskPerTrade = nATR > 5 ? 50m : 100m` (yüksek nATR’de 50 USDT, normalde 100). Böylece volatil coinlerde miktar küçülür. |
| **Günlük maksimum kayıp** | Belirli bir günlük zarar aşılırsa yeni alım durdurulsun. | Günlük realized + unrealized zarar > 500 USDT (veya başlangıç bakiyesinin %5’i) ise o gün yeni otomatik alım yapılmasın. |

**Uygulama:** CryptoAIService’te alım öncesi açık pozisyon sayısı ve (opsiyonel) günlük zarar kontrolü; CoinAnalyzer’da nATR’ye göre risk tutarı.

---

### F.4 Piyasa Rejimi Filtresi (Trend vs Range)

**Hedef:** Belirgin downtrend veya çok düşük ADX’te (trendsiz) alım yapmamak.

| Kural | Açıklama | Parametre / Uygulama |
|-------|----------|------------------------|
| **1h trend yönü** | Sadece yukarı trendde long al. | `RegressionSlope(1h) > 0` (zaten önerildi). Ek: son 20 mumun kapanış ortalaması > 40 mum ortalaması (kısa vadeli momentum yukarı). |
| **ADX eşiği** | Trend güçlüyse sinyal daha anlamlı. | `ADX(1h, 14) >= 20` (trendsiz piyasada ADX düşük). ADX < 15 ise otomatik alım yapılmasın veya sadece AAA kabul edilsin. |
| **4h mum konumu** | 4h’de fiyat bulutun üstünde veya en azından kritik destek üstünde. | 4h Ichimoku: `close > Min(senkouA, senkouB)` (4h için IsAboveCloud benzeri). Bu sağlanmıyorsa AA alımı yapılmasın, sadece AAA. |

**Uygulama:** CoinAnalyzer’da ADX hesaplanıp analiz objesine yazılır; rating ve otomatik alım koşullarında ADX ve 4h trend kullanılır.

---

### F.5 Ek Skor Bileşenleri (Kar Odaklı Ağırlıklar)

**Hedef:** Skor formülünde “kar getirme” ile korelasyonu yüksek faktörlere daha fazla ağırlık.

| Bileşen | Açıklama | Önerilen ağırlık / kullanım |
|---------|----------|-----------------------------|
| **ExpectedValue** | Zaten var; pozitif ve yüksek olanlar tercih edilsin. | Otomatik alımda `ExpectedValue > 0` zorunlu (mevcut). Ek: `ExpectedValue > (ortalamadan 0.5 std sapma)` gibi dinamik eşik (opsiyonel). |
| **R² (1h)** | Trend güvenilirliği; yüksek R2 daha az sahte kırılım. | Skor içinde R2’ye ek ağırlık (örn. Score’a `+ (R2 * 5)` gibi bonus). Veya sadece eşik: AA için R2 >= 0.65. |
| **Volume spike** | Ani hacim artışı = olası hareket başlangıcı. | `recentVol/avgVol >= 1.3` ise skora küçük bonus (+2–3 puan) veya “volume confirmed” bayrağı; bu bayrak varsa alım önceliği. |
| **FVG / SMC** | Kurumsal yapı; BOS_BULLISH zaten AAA’da. | AA için de “FVG Found” veya “BOS” varsa skor bonusu; böylece teknik yapı güçlü sinyaller öne çıkar. |

**Uygulama:** CoinAnalyzer’da Score hesaplaması ve CalculateRating içinde bu bileşenler kullanılır; ağırlıklar A/B test ile ayarlanabilir.

---

### F.6 Zaman ve Sıklık (Aşırı İşlem Yükünü Azaltma)

**Hedef:** Aynı sembole kısa sürede tekrar girmemek; piyasa “soğuduktan” sonra yeniden değerlendirmek.

| Kural | Açıklama | Parametre / Uygulama |
|-------|----------|------------------------|
| **Cooling-off** | Bir sembolde pozisyon kapatıldıktan sonra X dakika aynı sembole otomatik alım yapılmasın. | Örn. son 60 dakikada bu sembolde kapanan pozisyon varsa (TradeHistory’den kontrol) yeni alım yapma. Böylece aynı coin’de stop yedikten hemen sonra tekrar giriş azalır. |
| **Tarama sıklığı** | Çok sık tarama gereksiz yük ve aynı sinyallerin tekrarlanmasına yol açar. | Mevcut tarama aralığı korunabilir; ancak “son 2 taramada da AA/AAA çıkan” sembollere öncelik verilebilir (teyit). |
| **Günün saati** | Opsiyonel: likidite düşük saatlerde daha az alım veya daha sıkı kriter. | UTC 00:00–04:00 gibi düşük hacim saatlerinde sadece AAA veya min Score 80 gibi kısıtlama (isteğe bağlı). |

**Uygulama:** CryptoAIService’te alım öncesi TradeHistoryService’ten “son 1 saatte bu sembolde kapanan var mı?” kontrolü; varsa alım atlanır.

---

### F.7 Özet: Kar Odaklı Parametre Önerileri

| Parametre | Mevcut / Bölüm B | Kar odaklı öneri |
|-----------|-------------------|-------------------|
| Otomatik alım | AA, AAA | Aynı; ek: 4h slope > 0, ADX >= 20, hacim onayı |
| MIN_REWARD_RISK_RATIO | 1.5 | **2.0** |
| TRAILING_ACTIVATION_PERCENT | 1.0 | **1.5 veya 2.0** |
| R2 AA | 0.60 | **0.65** |
| R2 AAA | 0.75 | **0.78** |
| Max açık pozisyon | Yok | **20** (veya 15) |
| Risk per trade (yüksek nATR) | 100 | **50** (nATR > 5 ise) |
| Cooling-off (kapanan sembol) | Yok | **60 dakika** |
| Partial TP | Yok | **TP1 = Entry + 1*ATR’de %50 sat** (ileride) |

Bu kurallar uygulandığında: (1) daha az ama daha kaliteli işlem, (2) daha yüksek TP/SL oranı ve kademeli kâr alma, (3) pozisyon ve günlük risk tavanı, (4) trend ve hacim onayı ile sahte sinyallerin azalması, (5) aynı coinde tekrarlı girişin sınırlanması hedeflenir; net sonuç olarak kar artışı beklenir.

---

Bu doküman, algoritmanın kusursuz ve tekrarlanabilir şekilde uygulanması için gerekli tüm kuralları ve adımları içerir. **Kar etmek** için önce Bölüm B (Kusursuz Algoritma) uygulanmalı, ardından Bölüm F (Kar Odaklı Geliştirmeler) kademeli olarak devreye alınmalıdır. Geliştirme sırasında Bölüm B ana referans olarak kullanılmalıdır.
