# TradingBot Raporu — Projeye Entegrasyon Uygulama Planı

**Kaynak:** `TRADINGBOT_SCANNER_PORTFOLIO_ANALIZ_RAPORU.md`  
**Amaç:** Raporu bölüm bölüm, eksiksiz ve kapasiteye uygun parçalara bölerek projeye entegre etmek.  
**Kullanım:** Her faz tek seferde uygulanabilir; fazlar sırayla yapılmalıdır (bağımlılıklar belirtilmiştir).

---

## Plan Özeti

| Faz | Konu | Rapor bölümleri | Öncelik | Tahmini kapsam |
|-----|------|------------------|---------|-----------------|
| 1 | Win Rate + Portfolio metrik açıklamaları | B.5, C.10, §5.1, §5.2 | Düşük | 1–2 dosya |
| 2 | Sabitler / konfigürasyon (tek kaynak) | B.1 | Yüksek | Yeni config/sabit sınıfı |
| 3 | Otomatik alım sadece AA/AAA + PassesFilters + IsAboveCloud + Rating | B.2, C.1–C.3, §2.1–2.3 | Kritik | CoinAnalyzer, CryptoAIService |
| 4 | Whale/Sentiment 0; SL/TP formülleri ve RecommendedQuantity | B.2, C.4, C.5, §2.4–2.5 | Yüksek | CoinAnalyzer |
| 5 | Position.InitialStopLoss + trailing mantığı | B.4, C.9, §4.1 | Yüksek | Position, PositionService |
| 6 | Kademe ATR bazlı + kademe dolumunda SL/TP | B.3, C.6, C.8, §3.1, §3.3 | Kritik | OrderExecutor, Position |
| 7 | Arka plan görevi (ladder + risk periyodik) | B.3, C.7, §3.2, §4.2 | Kritik | BackgroundService / CryptoAIService |
| 8 | Portfolio: Manuel/Bot sekmesi | B.5, §5.3 | Orta | Portfolio.cshtml, API |
| 9 | Kar odaklı: parametreler + giriş kalitesi + ADX + cooling-off | Bölüm F | Orta | Config, CoinAnalyzer, CryptoAIService |
| 10 | Kar odaklı: max pozisyon, günlük zarar, partial TP (opsiyonel) | F.2, F.3 | Orta | CryptoAIService, PositionService |

---

## FAZ 1 — Win Rate Düzeltmesi ve Portfolio Metrik Açıklamaları

**Rapor referansı:** B.5, C.10, §5.1, §5.2  
**Dosyalar:** `MaskAl_UI\Views\TradingBot\Portfolio.cshtml`  
**Bağımlılık:** Yok. İlk uygulanacak faz.

### 1.1 Win Rate gösterimi

- **Sorun:** Backend WinRate’i zaten 0–100 aralığında gönderiyor; frontend bir kez daha `* 100` yapıyor → 2886% gibi hata.
- **Yapılacak:** Win Rate yazdığı satırı bulun (ör. `valWinRate` id’li element). `(stats.winRate * 100).toFixed(1)` kullanılıyorsa kaldırın.
- **Doğru kullanım:**  
  `document.getElementById('valWinRate').innerText = (stats.winRate != null ? Number(stats.winRate).toFixed(1) : 0) + '%';`
- **Kabul:** Sayfa yüklendiğinde Win Rate 0–100 aralığında (örn. 28.9%) görünmeli.

### 1.2 Toplam Kar/Zarar açıklaması

- **Yapılacak:** “Toplam Kar/Zarar” veya “Toplam K/Z” kartının hemen altına kısa açıklama ekleyin.
- **Metin önerisi:** “Açık pozisyonlar (henüz satılmadı).”
- **Kabul:** Kullanıcı bu metnin unrealized PnL’i ifade ettiğini anlayabilmeli.

### 1.3 Net getiri açıklaması

- **Yapılacak:** “Net getiri” veya “İşlem özeti”ndeki net getiri alanının yanına veya altına açıklama ekleyin.
- **Metin önerisi:** “Sadece kapanan işlemler” veya “Gerçekleşen kâr/zarar.”
- **Kabul:** Bu metrikle “Toplam K/Z” arasındaki fark (açık vs kapanan) netleşmeli.

---

## FAZ 2 — Sabitler ve Konfigürasyon (Tek Kaynak)

**Rapor referansı:** B.1  
**Dosyalar:** Yeni dosya veya `appsettings.json` + okuma sınıfı.  
**Bağımlılık:** Yok. Faz 3–4–5–6 bu sabitleri kullanacak.

### 2.1 Sabitler listesi (rapordan)

Aşağıdaki parametreler tek yerde toplanmalı (config veya static sınıf):

| Parametre | Önerilen değer | Açıklama |
|-----------|----------------|----------|
| MIN_SCORE_AAA | 85 | AAA için minimum skor |
| MIN_R2_AAA | 0.75m | AAA için minimum R² |
| MIN_SCORE_AA | 75 | AA için minimum skor |
| MIN_R2_AA | 0.60m | AA için minimum R² |
| MIN_SCORE_A | 70 | A için minimum skor |
| MIN_R2_A | 0.50m | A için minimum R² |
| K1_MIN | 1.8m | Stop loss ATR çarpanı alt sınırı |
| K1_LOW_VOL | 1.8m | Düşük volatilite SL çarpanı |
| K1_NORMAL | 2.0m | Normal volatilite SL çarpanı |
| K1_HIGH_VOL | 2.5m | Yüksek volatilite SL çarpanı |
| MIN_REWARD_RISK_RATIO | 1.5m | TP/SL oranı alt sınırı (k2/k1 ≥ bu) |
| RISK_PER_TRADE_USDT | 100m | İşlem başına risk (USDT) |
| MAX_POSITION_SIZE_USDT | 2000m | Sembol başına max pozisyon |
| LADDER_STAGE2_ATR_MULT | 0.5m | Kademe 2 limit: giriş - (bu * ATR) |
| LADDER_STAGE3_ATR_MULT | 1.0m | Kademe 3 limit: giriş - (bu * ATR) |
| TRAILING_ACTIVATION_PERCENT | 1.0m | Trailing’in devreye girmesi için min kâr % |
| TRAILING_PERCENT_BELOW_PEAK | 1.5m | Zirveden % aşağı trailing mesafesi |
| BACKGROUND_RISK_INTERVAL_SEC | 20 | Arka plan risk/kademe aralığı (saniye) |

### 2.2 Uygulama seçenekleri

**Seçenek A — appsettings.json:**  
`TradingBot:MinScoreAAA`, `TradingBot:K1Min` vb. ekleyin; bir `ITradingBotSettings` veya `TradingBotOptions` sınıfı ile okuyun (IOptions pattern).

**Seçenek B — Static sabit sınıfı:**  
`MaskAL.Domain.TradingBot` içinde `TradingBotConstants.cs` (veya benzeri) oluşturun; decimal sabitler burada tanımlı olsun. Config’e ihtiyaç yoksa bu daha hızlıdır.

### 2.3 Kabul

- Tüm magic number’lar (85, 0.75, 1.8, 100, 0.5, 1.0, 1.5, 20 vb.) tek kaynaktan geliyor.
- Faz 3–6 bu kaynağı kullanacak şekilde yazılabilir.

---

## FAZ 3 — Otomatik Alım Sadece AA/AAA, PassesFilters, IsAboveCloud, Rating Sıkılaştırma

**Rapor referansı:** B.2, C.1, C.2, C.3, §2.1, §2.2, §2.3  
**Dosyalar:** `MaskAL.Domain.TradingBot\Analysis\CoinAnalyzer.cs`, `MaskAl_UI\Services\CryptoAIService.cs`  
**Bağımlılık:** Faz 2 (sabitler) tercihen tamamlanmış olsun; yoksa sabitleri doğrudan kodda kullanabilirsiniz.

### 3.1 CoinAnalyzer — IsAboveCloud atanması

- **Konum:** `AnalyzeAsync` içinde, 1h klines ile Ichimoku hesaplandıktan sonra.
- **Yapılacak:** Ichimoku zaten hesaplanıyorsa (ör. `CalculateSubScore` veya ayrı bir çağrı), sonucu kullanın. Ana analiz akışında 1h klines ile `TechnicalIndicators.CalculateIchimoku(k1h)` çağrısı yapıp:
  - `analysis.IsAboveCloud = analysis.CurrentPrice > Math.Max(ichi.senkouA, ichi.senkouB);`
- **Kabul:** AAA kriterinde kullanılan `IsAboveCloud` artık gerçek Ichimoku bulutuna göre set ediliyor.

### 3.2 CoinAnalyzer — CalculateRating sıkılaştırma

- **Konum:** `CalculateRating` metodu.
- **Mevcut:** AA’da EV kontrolü yok; A’da R2 ve EV yok.
- **Yapılacak:**
  - **AAA:** Score ≥ MIN_SCORE_AAA, R2 ≥ MIN_R2_AAA, ExpectedValue > 0, **IsAboveCloud == true**, AuditLog’da "BOS_BULLISH".
  - **AA:** Score ≥ MIN_SCORE_AA, R2 ≥ MIN_R2_AA, **ExpectedValue > 0** ekleyin.
  - **A:** Score ≥ MIN_SCORE_A, **R2 ≥ MIN_R2_A**, **ExpectedValue > 0** ekleyin.
  - B: Score ≥ 50; aksi halde C.
- Sabitler Faz 2’deyse MIN_* kullanın; değilse 85, 0.75, 75, 0.60, 70, 0.50 kullanın.
- **Kabul:** AA ve A reytingleri artık EV ve (A için) R2 ile sınırlı.

### 3.3 CoinAnalyzer — PassesFilters hizalama

- **Konum:** PassesFilters’ın atandığı yer (ör. `GenerateRationale` sonunda veya rating hesaplandıktan sonra).
- **Mevcut:** Sadece AAA ve AA için true.
- **Yapılacak:** Otomatik alım ile aynı kural:  
  `PassesFilters = (InstitutionalRating == "AA" || InstitutionalRating == "AAA") && ExpectedValue > 0 && R2 >= MIN_R2_AA`
- **Kabul:** PassesFilters true olan analizler yalnızca AA veya AAA ve EV > 0 ve R2 yeterli.

### 3.4 CryptoAIService — Otomatik alım koşulu

- **Konum:** `OnOpportunityFound` veya otomatik alım yapan blok (ör. satır 109 civarı).
- **Mevcut:** `InstitutionalRating == "A" || "AA" || "AAA"` ile alım.
- **Yapılacak:** Sadece **AA ve AAA** için alım:  
  `(opp.InstitutionalRating == "AA" || opp.InstitutionalRating == "AAA")`  
  İsteğe bağlı: `opp.PassesFilters == true` kontrolü ekleyin.
- **Zaten varsa:** Aynı sembolde açık pozisyon kontrolü (`GetPositionBySymbol`) korunsun.
- **Kabul:** A reytingli coinlerde otomatik alım yapılmıyor; sadece AA ve AAA.

---

## FAZ 4 — Whale/Sentiment 0; SL/TP Formülleri ve RecommendedQuantity Tavanı

**Rapor referansı:** B.2 (adım 4 ve 9), C.4, C.5, §2.4, §2.5  
**Dosyalar:** `MaskAL.Domain.TradingBot\Analysis\CoinAnalyzer.cs`  
**Bağımlılık:** Faz 2 (sabitler) tercihen var.

### 4.1 WhaleTransfers ve SentimentScore

- **Konum:** `CoinAnalyzer.cs` içinde bu alanların atandığı satırlar (ör. 181–182).
- **Yapılacak:** Random atamayı kaldırın; skorlama ve alım kararında kullanılmıyorsa 0 atayın:  
  `analysis.WhaleTransfers = 0;`  
  `analysis.SentimentScore = 0m;`
- **Not:** Rationale’da “On-Chain Balina” gibi ifadeler bu sayılara bağlıysa, bu cümleleri kaldırın veya “veri yok” şeklinde nötr ifadeye çevirin.
- **Kabul:** Skor ve gerekçe artık rastgele Whale/Sentiment’e bağlı değil.

### 4.2 SL/TP formülleri — k1 alt sınırı

- **Konum:** k1’in hesaplandığı yer (volatilite rejimine göre 1.5 / 2.0 / 2.5).
- **Yapılacak:** k1 hesaplandıktan sonra alt sınır uygulayın:  
  `k1 = Math.Max(K1_MIN, k1)`  
  (K1_MIN = 1.8m; Faz 2’deki sabit.)
- **Kabul:** Düşük volatilitede bile k1 en az 1.8; dar stop azalır.

### 4.3 SL/TP formülleri — k2 ve TP/SL oranı

- **Konum:** k2’nin hesaplandığı yer.
- **Yapılacak:** k2 hesaplandıktan sonra:  
  `k2 = Math.Max(k2, k1 * MIN_REWARD_RISK_RATIO)`  
  (MIN_REWARD_RISK_RATIO = 1.5m; Faz 2’de.)
- **Kabul:** k2/k1 oranı en az 1.5.

### 4.4 RecommendedQuantity tavanı

- **Konum:** RecommendedQuantity’nin hesaplandığı yer (örn. riskPerUnit ve 100 USDT kullanılan satır).
- **Yapılacak:**  
  - `cashToRisk = RISK_PER_TRADE_USDT` (sabit veya config).  
  - `quantity = cashToRisk / riskPerUnit`  
  - Üst sınır: `quantity = Math.Min(quantity, MAX_POSITION_SIZE_USDT / CurrentPrice)`  
  Böylece tek sembolde aşırı büyük pozisyon açılmaz.
- **Kabul:** Hesaplanan miktar hem risk başına tutarla hem max pozisyon büyüklüğüyle sınırlı.

---

## FAZ 5 — Position.InitialStopLoss ve Trailing Mantığı

**Rapor referansı:** B.4, C.9, §4.1  
**Dosyalar:** `MaskAL.Domain.TradingBot\Models\Position.cs`, `MaskAL.Domain.TradingBot\Services\PositionService.cs`  
**Bağımlılık:** Faz 2 (TRAILING_ACTIVATION_PERCENT, TRAILING_PERCENT_BELOW_PEAK).

### 5.1 Position modeli — InitialStopLoss

- **Konum:** `Position.cs`.
- **Yapılacak:** Yeni property ekleyin: `public decimal InitialStopLoss { get; set; }`
- **Veritabanı:** Eğer Position entity ise ve migration kullanıyorsanız, migration ile sütun ekleyin; yoksa in-memory/JSON’da tutuluyorsa sadece property yeterli.
- **Kabul:** Her pozisyon objesi InitialStopLoss taşıyabilir.

### 5.2 Açılışta InitialStopLoss atanması

- **Konum:** `PositionService.OpenPosition` (ve pozisyon oluşturulan her yer).
- **Yapılacak:** StopLoss atandığında aynı değeri InitialStopLoss’a da yazın:  
  `pos.StopLoss = stopLoss;`  
  `pos.InitialStopLoss = stopLoss;`
- **Kabul:** Yeni açılan her pozisyonda InitialStopLoss = StopLoss.

### 5.3 Kademe dolumunda InitialStopLoss (Faz 6 ile uyum)

- **Konum:** Kademe dolumunda SL güncellenen yer (OrderExecutor, ProcessPendingLadderOrdersAsync — Faz 6’da yapılacak).
- **Yapılacak:** SL yeniden hesaplandığında:  
  `pos.StopLoss = newSL;`  
  `pos.InitialStopLoss = newSL;`  
  Böylece yeni ortalama girişe göre “orijinal” stop güncellenir; trailing bu değerin altına inmez.
- **Kabul:** Kademe dolumundan sonra trailing hâlâ orijinal stop’u ezmiyor.

### 5.4 UpdatePositionsRiskAsync — Trailing kuralları

- **Konum:** `PositionService.UpdatePositionsRiskAsync`; trailing stop’un uygulandığı blok.
- **Yapılacak:**
  1. Kâr eşiği: `unrealizedPercent = (price - pos.EntryPrice) / pos.EntryPrice * 100`. Trailing’i **sadece** `unrealizedPercent >= TRAILING_ACTIVATION_PERCENT` (örn. 1.0) ise uygulayın.
  2. Zirve güncelleme: `price > pos.LastPeakPrice` ise `pos.LastPeakPrice = price`.
  3. Yeni stop: `newStop = price * (1 - TRAILING_PERCENT_BELOW_PEAK/100)` (örn. %1.5 aşağı).
  4. **Orijinal stop’u ezmeme:**  
     `pos.StopLoss = Math.Max(newStop, pos.InitialStopLoss);`
- **Kabul:** Trailing sadece kâr eşiğinden sonra devreye giriyor; StopLoss asla InitialStopLoss’un altına inmiyor.

---

## FAZ 6 — Kademe Limit Fiyatları ATR Bazlı; Kademe Dolumunda SL/TP

**Rapor referansı:** B.3, C.6, C.8, §3.1, §3.3  
**Dosyalar:** `MaskAL.Domain.TradingBot\Services\OrderExecutor.cs`, `MaskAL.Domain.TradingBot\Models\Position.cs` (ATR saklama isteğe bağlı)  
**Bağımlılık:** Faz 2 (LADDER_STAGE2_ATR_MULT, LADDER_STAGE3_ATR_MULT); Faz 5 (InitialStopLoss).

### 6.1 ExecuteLadderedOrderAsync — Kademe 2 ve 3 limit fiyatları

- **Konum:** Kademe 2 ve 3 limit fiyatlarının hesaplandığı yer (şu an muhtemelen CurrentPrice * 0.995 ve * 0.985).
- **Yapılacak:**  
  - `price2 = analysis.CurrentPrice - LADDER_STAGE2_ATR_MULT * analysis.ATR`  
  - `price3 = analysis.CurrentPrice - LADDER_STAGE3_ATR_MULT * analysis.ATR`  
  - Eğer price2 veya price3 <= 0 veya makul değilse fallback:  
    `price2 = analysis.CurrentPrice * 0.995m`, `price3 = analysis.CurrentPrice * 0.985m`
- Order nesnelerine LimitPrice bu fiyatlarla set edilir.
- **Kabul:** Kademe 2/3 fiyatları ATR ile ilişkili; volatilite yüksek sembollerde daha geniş aralık.

### 6.2 ATR’nin kademe dolumunda kullanılması

- **Seçenek A:** Pozisyon açılışında ATR’yi pozisyona veya ilgili order’a yazın (Position’a `ATRAtOpen` gibi alan eklenebilir). Kademe dolumunda bu ATR ile SL/TP hesaplayın.
- **Seçenek B:** Kademe dolumunda sembol için güncel klines çekip ATR hesaplayın (GetKlines + TechnicalIndicators.CalculateATR).
- **Seçenek C:** ATR yoksa varsayılan: `atr = pos.EntryPrice * 0.02m` (örn. %2).
- **Kabul:** Kademe dolumunda SL/TP hesaplamak için bir ATR değeri kullanılabiliyor.

### 6.3 ProcessPendingLadderOrdersAsync — Mevcut pozisyona ekleme

- **Konum:** Limit dolduğunda mevcut pozisyona miktar ve ortalama fiyat güncellenen blok.
- **Yapılacak:** Miktar ve ortalama giriş güncellendikten sonra:
  - Yeni ortalama: `avgEntry = (pos.Quantity * pos.EntryPrice + order.Quantity * fillPrice) / (pos.Quantity + order.Quantity)` (zaten yapılıyorsa aynı).
  - Yeni SL/TP: `newSL = avgEntry - k1*ATR`, `newTP = avgEntry + k2*ATR` (k1=2.0, k2=3.0 varsayılan veya sabitlerden). ATR 6.2’deki yöntemle.
  - `pos.StopLoss = newSL`, `pos.TakeProfit = newTP`, `pos.InitialStopLoss = newSL`.
- **Kabul:** Kademe dolumunda pozisyonun SL/TP’si yeni ortalama girişe göre güncelleniyor.

### 6.4 ProcessPendingLadderOrdersAsync — Yeni pozisyon (kademe 2/3 önce doldu)

- **Konum:** Limit dolduğunda ilgili sembolde pozisyon yoksa açılan blok.
- **Mevcut:** `OpenPosition(..., 0, 0)` ile SL=0, TP=0 açılabiliyor.
- **Yapılacak:** newSL ve newTP hesaplayın (avgEntry = fillPrice veya order fiyatı; ATR 6.2’deki gibi).  
  `OpenPosition(..., newSL, newTP, ...)` ile açın; **asla (0, 0) ile açmayın.**
- **Kabul:** Kademe 2 veya 3 ilk dolduğunda açılan pozisyonda da SL ve TP > 0.

---

## FAZ 7 — Arka Plan Görevi (Ladder + Risk Periyodik)

**Rapor referansı:** B.3, C.7, §3.2, §4.2  
**Dosyalar:** Yeni `TradingBackgroundService` veya `CryptoAIService` içinde hosted service / timer.  
**Bağımlılık:** Faz 2 (BACKGROUND_RISK_INTERVAL_SEC); OrderExecutor ve PositionService’e erişim.

### 7.1 Periyodik işlem tanımı

Her **BACKGROUND_RISK_INTERVAL_SEC** (örn. 20) saniyede:

1. `ProcessPendingLadderOrdersAsync(userId)` — demo_user veya config’teki kullanıcı.
2. `UpdateAllPositionPricesAsync(userId)` — açık pozisyonların fiyatlarını güncelle.
3. `UpdatePositionsRiskAsync(userId, callback)` — SL/TP/trailing kontrolü; tetiklenen pozisyonlar için satış (callback ile ExecuteMarketOrderAsync vb.).

### 7.2 Uygulama yeri

- **Seçenek A:** Yeni sınıf `TradingBackgroundService : BackgroundService` (veya IHostedService). Timer ile 20 sn’de bir yukarıdaki 3 adımı çalıştırın. DI’da OrderExecutor, PositionService, gerekirse IMarketDataService enjekte edilir.
- **Seçenek B:** CryptoAIService zaten çalışıyorsa, bu serviste bir System.Timers.Timer veya PeriodicTimer ile aynı 3 adımı çağırın.
- **Kabul:** GetPortfolio çağrılmadan da (sayfa kapalıyken) kademe dolumu ve SL/TP tetiklemesi periyodik çalışıyor.

### 7.3 GetPortfolio

- Mevcut davranış korunabilir: GetPortfolio içinde de aynı UpdateAllPositionPricesAsync, ProcessPendingLadderOrdersAsync, UpdatePositionsRiskAsync çağrıları yapılmaya devam eder (anlık güncel veri için). Tek tetikleyici artık sadece GetPortfolio değil; arka plan da tetikliyor.

---

## FAZ 8 — Portfolio: Manuel / Bot Sekmesi veya Filtre

**Rapor referansı:** B.5, §5.3  
**Dosyalar:** `MaskAl_UI\Views\TradingBot\Portfolio.cshtml`, gerekirse `TradingBotController.GetPortfolio` (zaten pozisyonlar triggerSource ile geliyorsa değişiklik gerekmez).

### 8.1 Veri

- Pozisyonların `TriggerSource` alanı var (örn. "BOT_DISCOVERED", "MANUAL").
- “Tümü”, “Scanner Tetiklenen” (BOT_DISCOVERED) zaten varsa; “Manuel / Bot (N)” veya “Scanner dışı” ekleyin.

### 8.2 UI

- Sekme veya filtre butonu: “Manuel / Bot” veya “Scanner dışı”. Tıklandığında `triggerSource !== 'BOT_DISCOVERED'` olan pozisyonlar listelenir.
- Sayı (N) bu filtreye uyan pozisyon sayısı olabilir.
- **Kabul:** Kullanıcı scanner dışı (manuel/diğer) pozisyonları ayrı görebiliyor.

---

## FAZ 9 — Kar Odaklı: Parametreler, Giriş Kalitesi, ADX, Cooling-off

**Rapor referansı:** Bölüm F (F.1, F.4, F.6, F.7 kısmen)  
**Dosyalar:** Config/sabitler, `CoinAnalyzer.cs`, `CryptoAIService.cs`, gerekirse `TradeHistoryService`  
**Bağımlılık:** Faz 2, 3, 7 tamamlanmış olmalı.

### 9.1 Parametreler (config veya sabit)

- MIN_REWARD_RISK_RATIO = **2.0** (Bölüm B’de 1.5; F.7’de 2.0).
- TRAILING_ACTIVATION_PERCENT = **1.5** veya 2.0.
- R2 AA = **0.65**, R2 AAA = **0.78** (F.7).
- MAX_OPEN_POSITIONS = **20** (veya 15).
- COOLING_OFF_MINUTES = **60**.
- (Opsiyonel) Günlük max kayıp: 500 USDT veya bakiyenin %5’i.

### 9.2 Giriş kalitesi (CoinAnalyzer)

- **Çok zaman dilimi:** Score1h >= 65, Score4h >= 65, RegressionSlope(1h) > 0; rating/PassesFilters’ta kullanın.
- **Hacim onayı:** recentVolume/avgVolume >= 1.2 (son 5 mum / 20 mum). Bu yoksa otomatik alım yapma veya sadece AAA.
- **Z-Score:** ZScore < 2.0 (aşırı tepede alım yapma); otomatik alım veya PassesFilters’ta kullanın.
- **R2 sıkılaştırma:** AA için R2 >= 0.65, AAA için R2 >= 0.78 (Faz 3’te 0.60/0.75 ise burada güncelleyin).

### 9.3 ADX ve 4h bulut (CoinAnalyzer)

- **ADX:** 1h klines ile ADX(14) hesaplayın; analiz objesine `ADX1h` veya benzeri yazın. Otomatik alım veya AA kriteri: ADX >= 20 (ADX < 15 ise alım yapma veya sadece AAA).
- **4h IsAboveCloud:** 4h Ichimoku hesaplayıp `close > Max(senkouA, senkouB)`. Bu sağlanmıyorsa AA alımı yapılmasın (sadece AAA) — CryptoAIService veya rating mantığında.

### 9.4 Cooling-off (CryptoAIService)

- Alım öncesi: TradeHistoryService’ten “son COOLING_OFF_MINUTES dakikada bu symbol’de kapanan işlem var mı?” kontrolü. Varsa bu sembol için otomatik alım yapma.
- **Kabul:** Aynı sembole stop yedikten hemen sonra tekrar giriş azalır.

### 9.5 Max açık pozisyon (CryptoAIService)

- Otomatik alım öncesi: Açık pozisyon sayısı >= MAX_OPEN_POSITIONS ise yeni alım yapma.
- **Kabul:** Eşzamanlı açık pozisyon sayısı tavanla sınırlı.

---

## FAZ 10 — Kar Odaklı: Günlük Zarar Limiti, Risk Başına (nATR), Partial TP (Opsiyonel)

**Rapor referansı:** F.2, F.3  
**Dosyalar:** `CryptoAIService.cs`, `CoinAnalyzer.cs`, `PositionService.cs`  
**Bağımlılık:** Faz 9.

### 10.1 Günlük maksimum kayıp (opsiyonel)

- Günlük realized + unrealized zarar hesapla (TradeHistory + açık pozisyonlar). Bu değer > 500 USDT (veya bakiyenin %5’i) ise o gün yeni otomatik alım yapma. CryptoAIService’te alım öncesi kontrol.

### 10.2 Risk başına tutar — yüksek nATR (CoinAnalyzer)

- nATR = ATR / CurrentPrice * 100 (veya benzeri). nATR > 5 ise risk tutarı 50 USDT, değilse 100 USDT kullanın (RecommendedQuantity hesaplarken). Böylece volatil coinlerde miktar küçülür.

### 10.3 Partial TP (ileride)

- F.2’de tarif edilen: TP1 = Entry + 1*ATR’de pozisyonun %40–50’sini sat; kalan için TP2 ve trailing. Bu, PositionService ve satış mantığında “kısmi kapanış” ve “kalan miktar için SL/TP” takibi gerektirir. İlk aşamada atlanabilir; Bölüm B tamamlandıktan sonra eklenebilir.

---

## Uygulama Sırası Özeti (Rapor D.1 + Bu Plan)

1. **Faz 1** — Win Rate + metrik açıklamaları  
2. **Faz 2** — Sabitler/config  
3. **Faz 3** — AA/AAA + PassesFilters + IsAboveCloud + Rating  
4. **Faz 4** — Whale/Sentiment 0 + SL/TP formülleri + RecommendedQuantity tavan  
5. **Faz 5** — InitialStopLoss + trailing  
6. **Faz 6** — Kademe ATR + kademe dolumunda SL/TP  
7. **Faz 7** — Arka plan görevi  
8. **Faz 8** — Manuel/Bot sekmesi  
9. **Faz 9** — Kar odaklı: parametreler, giriş kalitesi, ADX, cooling-off, max pozisyon  
10. **Faz 10** — Kar odaklı: günlük zarar, nATR risk, (opsiyonel) partial TP  

---

## Kabul Kriterleri (Rapor D.2) — Tüm Fazlar Sonrası

- Hiçbir açık pozisyon SL=0 ve TP=0 ile oluşturulmuyor.  
- Otomatik alım yalnızca AA veya AAA reytingi ile yapılıyor; A ile otomatik alım yok.  
- Aynı sembolde zaten açık pozisyon varken tekrar otomatik alım yapılmıyor.  
- Win Rate arayüzde 0–100 aralığında doğru gösteriliyor.  
- Kademe 2/3 dolumu ve SL/TP tetiklemesi, sayfa açık olmasa bile periyodik job ile çalışıyor.  
- Trailing stop orijinal stop’u aşağı çekmiyor; sadece kâr eşiğinden sonra devreye giriyor.  
- PassesFilters ile otomatik alım kriteri tek mantıkla uyumlu (AA/AAA + EV > 0 + R2).  

---

*Bu plan, `TRADINGBOT_SCANNER_PORTFOLIO_ANALIZ_RAPORU.md` dokümanındaki Bölüm A–F ve D.1 uygulama sırasına göre hazırlanmıştır. Her faz, tek oturumda uygulanabilecek kapasitede bölünmüştür.*
