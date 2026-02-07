# Scanner → Portfolio Otomatik Alım Kuralları

Bu belge, **Scanner**'ın ne bulması gerektiğini ve **TradingBot/Portfolio**'nun **neye göre otomatik alım yaptığını** tek kaynakta toplar.

---

## 1. Genel akış

```
Scanner (MarketScanner) → CoinAnalyzer → her sembol için analiz
       ↓
CryptoAIService.OnOpportunityFound(opp)
       ↓
Rating AA veya AAA mı? (IsAutoBuyRating) → EVET ise TryAutoBuyAsync(opp)
       ↓
TryAutoBuyAsync içinde: PassesFilters + SL/TP + pozisyon/cooldown/günlük limit kontrolleri
       ↓
Hepsi geçerse → OrderExecutor.ExecuteLadderedOrderAsync → POZİSYON AÇILIR (Portfolio’da görünür)
```

**Özet:** Scanner bir coin’i **AA** veya **AAA** reytingi ile işaretleyip **PassesFilters = true** ve geçerli SL/TP üretirse; ardından pozisyon/cooldown/günlük limit kontrolleri de geçerse **Portfolio tarafında otomatik alım** yapılır.

---

## 2. Portfolio neye göre alım yapar?

Otomatik alım **yalnızca** aşağıdaki koşulların **hepsi** sağlandığında tetiklenir.

### 2.1 Reyting şartı (ilk filtre)

- **Kurumsal reyting (InstitutionalRating)** **AA** veya **AAA** olmalı.  
- **A, B, C** reytingli coin’lerde **otomatik alım yapılmaz**.

### 2.2 PassesFilters = true

Scanner’dan gelen analizde **PassesFilters** aşağıdakilerin hepsi sağlanırsa `true` olur:

| Koşul | Açıklama |
|-------|----------|
| Reyting AA veya AAA | Zaten 2.1’de kontrol ediliyor; PassesFilters içinde de geçer. |
| ExpectedValue (EV) > 0 | İşlemin beklenen değeri pozitif olmalı. |
| R² ≥ 0,65 | Trend güvenilirliği (PassesFiltersMinR2 = MinR2Aa). |
| StopLoss > 0 ve TakeProfit > 0 | Geçerli SL/TP hesaplanmış olmalı. |
| Z-Score giriş filtresi | Z-Score < 2,0 (aşırı tepede alım yapılmaz). |
| Hacim onayı | Son 5 mum ortalama hacim / son 20 mum ortalama hacim ≥ 1,2. |
| Çok zaman dilimi | Score1h ≥ 65, Score4h ≥ 65 ve 1h regresyon eğimi (slope) > 0. |

**Kod tarafı:**  
`PassesFilters = (InstitutionalRating == "AA" || InstitutionalRating == "AAA") && ExpectedValue > 0 && R2 >= 0.65m && StopLoss > 0 && TakeProfit > 0 && zScoreOk && volumeConfirmed && multiTimeframeOk`

### 2.3 TryAutoBuyAsync içi kontroller

Reyting AA/AAA ve PassesFilters geçtikten sonra, **alım öncesi** şunlar kontrol edilir:

| Kontrol | Açıklama |
|---------|----------|
| PassesFilters | `false` ise alım yapılmaz. |
| StopLoss ve TakeProfit | İkisi de > 0 olmalı. |
| Aynı sembolde açık pozisyon | Varsa tekrar alım yapılmaz. |
| Cooling-off | Bu sembolde **son 60 dakika** içinde kapanan işlem varsa alım yapılmaz. |
| Maksimum açık pozisyon | Açık pozisyon sayısı **20**’den az olmalı. |
| Günlük zarar limiti | Bugünkü **gerçekleşen zarar** + **açık pozisyonlardaki gerçekleşmemiş zarar** toplamı: **500 USDT**’yi **veya** bakiyenin **%5**’ini aşmamalı. |

Hepsi geçerse **ExecuteLadderedOrderAsync** çağrılır; yani kademeli (market + limit) emirle alım yapılır ve pozisyon Portfolio’da görünür.

---

## 3. Scanner ne bulmalı ki alım tetiklensin?

Scanner’ın (CoinAnalyzer’ın) bir coin için **otomatik alım adayı** üretmesi için o coin’in **AA veya AAA** alması ve **PassesFilters**’ın true olması gerekir. Bu da aşağıdaki bulgulara bağlıdır.

### 3.1 AAA için Scanner’da gerekenler (kısa)

- **Skor** ≥ 85  
- **R²** ≥ 0,78  
- **EV** > 0  
- **1h Ichimoku:** Fiyat bulut üstünde (IsAboveCloud)  
- **SMC:** BOS_BULLISH tespiti (yapı kırılımı)  
- **Volatilite:** nATR makul aralıkta (aşırı yüksek değil)  
- **Pump tuzak:** Tespit edilmemiş olmalı  

### 3.2 AA için Scanner’da gerekenler (kısa)

- **Skor** ≥ 75  
- **R²** ≥ 0,65  
- **EV** > 0  
- **ADX(1h, 14)** ≥ 20 (trend gücü)  
- **4h Ichimoku:** Fiyat 4h bulut üstünde (IsAboveCloud4h)  

### 3.3 PassesFilters için ek bulgular

- **Z-Score** < 2,0  
- **Hacim:** Son 5 mum / son 20 mum ortalama hacim ≥ 1,2  
- **Score1h** ≥ 65, **Score4h** ≥ 65, **1h slope** > 0  
- **StopLoss / TakeProfit:** ATR tabanlı (k1/k2) hesaplanmış ve ikisi de > 0  

Bu koşullar sağlandığında analiz çıktısında **PassesFilters = true** ve **IsTradeable = true** olur; reyting de AA veya AAA ise **otomatik alım denenecek** (2.3’teki pozisyon/cooldown/limit kontrolleri de geçerse).

---

## 4. Örnek: Alımın tetiklenmesi

Aşağıdaki örnek, **tek bir coin** için Scanner çıktısı ve Portfolio’nun neden alım yaptığını adım adım gösterir.

### 4.1 Varsayılan senaryo

- **Sembol:** BTCUSDT  
- **Scanner** (CoinAnalyzer) bu sembolü taradı ve aşağıdaki sonucu üretti.

### 4.2 Scanner çıktısı (CoinAnalysis) – örnek değerler

| Alan | Örnek değer | Alım için gerekli mi? |
|------|-----------------|------------------------|
| Symbol | BTCUSDT | Evet |
| InstitutionalRating | **AA** | Evet (AA veya AAA) |
| Score | 78 | Evet (AA için ≥ 75) |
| R2 | 0,68 | Evet (≥ 0,65) |
| ExpectedValue | 0,0025 | Evet (> 0) |
| StopLoss | 96500 | Evet (> 0) |
| TakeProfit | 98500 | Evet (> 0) |
| ZScore | 0,8 | Evet (< 2) |
| Score1h | 72 | Evet (≥ 65) |
| Score4h | 70 | Evet (≥ 65) |
| RegressionSlope (1h) | 0,00012 | Evet (> 0) |
| ADX | 24 | Evet (AA için ≥ 20) |
| IsAboveCloud4h | true | Evet (AA için) |
| Hacim oranı (son 5/20) | 1,35 | Evet (≥ 1,2) |
| PassesFilters | **true** | Evet |
| RecommendedQuantity | 0,015 | – |

### 4.3 CryptoAIService tarafı

1. **OnOpportunityFound(opp)** çağrılır.  
2. **IsAutoBuyRating(opp.InstitutionalRating)** → "AA" → **true** → **TryAutoBuyAsync** çağrılır.  
3. **TryAutoBuyAsync** içinde:
   - PassesFilters = true ✓  
   - StopLoss > 0, TakeProfit > 0 ✓  
   - Bu kullanıcıda BTCUSDT açık pozisyon yok ✓  
   - Son 60 dk içinde BTCUSDT kapanan işlem yok ✓  
   - Açık pozisyon sayısı < 20 ✓  
   - Günlük zarar limiti aşılmamış ✓  
4. **ExecuteLadderedOrderAsync(userId, opp, "BOT_DISCOVERED")** çalıştırılır.  
5. Emir başarılıysa pozisyon açılır; **ReceiveBotBuy** ile UI’a (Scanner/Portfolio) bildirim gider.

### 4.4 Portfolio’da görünen

- **Yeni açık pozisyon:** BTCUSDT, BOT_DISCOVERED, önerilen miktarın kademe oranına göre (ör. %40 market) alım yapılmış.
- Kullanıcı **TradingBot/Portfolio** sayfasında bu pozisyonu görür; gerekirse manuel kapatır veya SL/TP/trailing ile takip eder.

### 4.5 Aynı coin, alım yapılmayan varyant

- **InstitutionalRating = "A"** kalsın, diğer değerler aynı olsun.  
  → **IsAutoBuyRating("A")** = false → **TryAutoBuyAsync hiç çağrılmaz** → **Otomatik alım yapılmaz.**  
  Coin yine Scanner’da listelenebilir; sadece otomatik alım tetiklenmez.

- **PassesFilters = false** olsun (ör. Z-Score = 2,5 veya hacim oranı 1,1).  
  → Reyting AA olsa bile **TryAutoBuyAsync** içinde ilk kontrolde çıkılır → **Alım yapılmaz.**

---

## 5. Özet tablo: Scanner ne bulmalı, Portfolio neye göre alım yapar?

| # | Scanner’ın bulması / üretmesi | Portfolio’nun alım yapması |
|---|--------------------------------|-----------------------------|
| 1 | InstitutionalRating = **AA** veya **AAA** | Bu reytinglerde otomatik alım denenir. |
| 2 | PassesFilters = **true** (EV>0, R²≥0,65, SL/TP>0, Z-Score, hacim, çok zaman dilimi) | PassesFilters false ise alım yapılmaz. |
| 3 | StopLoss > 0, TakeProfit > 0 | Geçerli SL/TP yoksa alım yapılmaz. |
| 4 | – | Aynı sembolde açık pozisyon varsa alım yapılmaz. |
| 5 | – | Son 60 dk’da bu sembolde kapanan işlem varsa (cooldown) alım yapılmaz. |
| 6 | – | Açık pozisyon sayısı 20’ye ulaştıysa alım yapılmaz. |
| 7 | – | Günlük zarar limiti (500 USDT veya bakiyenin %5’i) aşıldıysa alım yapılmaz. |

**Tek cümle:**  
**Scanner**, bir coin için **AA/AAA** reytingi ve **PassesFilters = true** ile geçerli **SL/TP** üretmeli; **Portfolio** tarafında da aynı sembolde açık pozisyon olmamalı, cooldown/max pozisyon/günlük zarar limiti aşılmamalıdır. Bu koşullar sağlandığında **TradingBot/Portfolio** otomatik alım yapar.

---

*Bu belge, CryptoAIService.TryAutoBuyAsync, CoinAnalyzer.BuildRationale (PassesFilters) ve TradingBotConstants (AutoBuyRatings, CoolingOffMinutes, MaxOpenPositions, IsDailyLossLimitExceeded) ile uyumludur.*
