# Dinamik Algoritma Nasıl Oluşuyor?

Bu doküman, **Hızlı Al-Sat Analizi** ekranındaki “dinamik algoritma”nın nasıl üretildiğini, taramadaki yükselenlerin neden yükseldiği araştırmasının hangi değerlere baktığını ve bu çıktıların canlı taramaya nasıl taşındığını özetler.

---

## 1. Genel Akış

```
[Tüm zaman dilimlerini tara]  →  Yükselenler araştırması (ham veri)
        ↓
   Kazananlardan aralık çıkar (momentum, volatilite)
        ↓
   Dinamik sorgu (minMom, maxMom, minVol, maxVol)
        ↓
   Canlı tarama bu aralığa göre filtrelenir
```

Özetle: **Taramadaki yükselenlerin (gerçek getiri > 0) momentum ve volatilite dağılımı** hesaplanıyor; bu dağılımdan **aralıklar** çıkarılıyor ve **canlı taramada sadece bu aralığa düşen coinler** listeleniyor. Yani “neden yükseliyor?” sorusuna, geçmişte yükselmiş coinlerin o andaki özellikleriyle cevap veriliyor; aynı özellikler canlıda aranıyor.

---

## 2. Taramadaki Yükselenler — Hangi Değerlere Bakılıyor?

### 2.1. Çoklu Zaman Dilimi Taraması

- **Buton:** “Tüm zaman dilimlerini tara”
- **API:** `POST /TradingBot/GetAllCoinsRawMoveAnalysis`
- **Parametre:** `lookbackMinutes` — 5, 10, 15, 30, 45, 60 dakika için **ayrı ayrı** istek atılır (6 dilim paralel).

Bu istek, “X dakika önce bu coin hangi koşullardaydı ve şimdi gerçekten ne kadar getirdi?” sorusunu cevaplar. Yani **yükselenler araştırması** burada yapılır.

### 2.2. Her Sembol İçin Hesaplanan Ham Metrikler (Backend)

Backend’de `FastAlSatAnalysisService.GetRawLookbackMetricsAsync(symbol, lookbackMinutes)` çağrılır. Bu fonksiyon **X dakika önceki** anı referans alır ve o andaki şu değerleri üretir:

| Değer | Açıklama | Nasıl hesaplanır |
|-------|----------|-------------------|
| **priceAgo** | X dakika önceki kapanış fiyatı | 5m mum serisinde `lookbackMinutes` geriye gidilerek ilgili mumun Close değeri |
| **momentum5mPct** | 5 dakikalık momentum % | O penceredeki 5m mumlarında: (son mum Close − ilk mum Open) / Open × 100 |
| **momentum1mPct** | 1 dakikalık momentum % | 1m mumlarında benzer şekilde 30 mumluk pencerede (Close−Open)/Open × 100 |
| **volatilityPct** | 5m volatilite % | İlgili 5m mumlarının (High−Low)/Open × 100 değerlerinin ortalaması |
| **momentum1hPct** | 1 saatlik trend % | 1h mum serisinde (son Close − ilk Open) / Open × 100 |
| **rationale** | Açıklama metni | “5m momentum: %X.XX \| 1m momentum: %X.XX \| 5m volatilite: %X.XX \| 1h trend: %X.XX” |

Bu metrikler **o anki piyasa durumunu** (momentum, volatilite, 1h trend) tanımlar; yani “neden yükseliyor / düşüyor?” araştırmasının **bakılan değerleri** bunlardır.

### 2.3. Gerçek Getiri (actualReturnPct)

- Backend, **şu anki fiyatı** (ticker) alır.
- **actualReturnPct** = (şu anki fiyat − priceAgo) / priceAgo × 100  
Yani: “X dakika önce bu koşullarda (yukarıdaki momentum/volatilite ile) olan coin, şimdi kaç % getirdi?”

- **Yükselen:** `actualReturnPct > 0`  
- **Kazanan listesi:** Sadece bu yükselenler, dinamik sorgu üretiminde kullanılır.

Frontend’e her dilim için `ReceiveRawMarketMoveItem` ile şu alanlar gider: `symbol`, `lookbackMinutes`, `priceAgo`, `currentPrice`, `actualReturnPct`, `momentum5mPct`, `momentum1mPct`, `volatilityPct`, `momentum1hPct`, `nedenText`, `rationale`.

---

## 3. Dinamik Sorgunun Oluşturulması (Kazananlardan Aralık)

### 3.1. Girdi: Kazananlar

- Her zaman dilimi (5, 10, 15, 30, 45, 60 dk) için `allTimeWinnersByMinutes[dakika]` listesi doldurulur.
- **Kazanan:** `actualReturnPct > 0` olan kayıtlar.
- Dinamik sorgu, sadece bu **kazananlar** üzerinden hesaplanır; düşen veya sıfır getirili coinler dahil edilmez.

### 3.2. buildDynamicQueryFromWinners(winners)

Frontend’deki fonksiyon kabaca şunu yapar:

1. **Momentum blend (her kazanan için):**  
   `(momentum5mPct + momentum1mPct) / 2`
2. **Volatilite:** Her kazanandaki `volatilityPct`.
3. **Yüzdelikler:**  
   - Momentum blend için: P5, P25, P50, P75, P95  
   - Volatilite için: P5, P25, P50, P75, P95  
4. **Aralık (sorgu):**  
   - `minMom = P25 − 0.2`, `maxMom = P75 + 0.2`  
   - `minVol = max(0, P25 − 0.2)`, `maxVol = P75 + 0.2`  
   - Ayrıca `winnerCount` ve tüm yüzdelikler saklanır (log/badge için).

Sonuç: **“Gerçekten yükselmiş coinlerin momentum ve volatilite dağılımının ortası”** bir aralık olarak dinamik sorgu haline gelir. Bu aralık, **canlı taramada bakılacak değerler** için referans olur.

---

## 4. Canlı Taramaya Nasıl Gidiyor?

### 4.1. Canlı Tarama Verisi

- **API:** `POST /TradingBot/GetFastAlSatAnalysis`  
- **Parametreler:** `windowMinutes` (seçilen dilim, örn. 30), isteğe bağlı `symbols` (açık pozisyonlar için sadece o semboller).
- Bu API, **şu anki** fiyat, order book, kline vb. ile tam algoritmayı çalıştırır ve her sembol için `probUp30m`, `probDown30m`, `expectedUpPct`, `momentumPct`, `volatilityPct`, `rating` (A/B/C) vb. döner.

### 4.2. Dinamik Sorgunun Uygulanması

- Seçilen zaman dilimine göre **o dilimin** dinamik sorgusu alınır:  
  `dynamicQueryByMinutes[liveDisplayTimeframe]` veya `dynamicLiveQuery`.
- Canlı sonuçlar (`opportunities`) **applyDynamicQueryToLive(opps, query)** ile filtrelenir:
  - Her coin için **momentumPct** ve **volatilityPct** (canlı algoritma çıktısı) alınır.
  - Bu değerler, kazananlardan türetilen **minMom–maxMom** ve **minVol–maxVol** aralığına düşüyorsa coin “dinamik filtreye uyuyor” kabul edilir.
  - Uygun olanlar önce listelenir; uygun olmayanlar da (isteğe bağlı) skora göre sıralanabilir.

Yani: **Taramadaki yükselenlerin momentum/volatilite aralığı** → **canlıdaki coinlerin aynı metrikleri** bu aralıkta mı diye kontrol edilir; evet ise canlı listede öne çıkarılır / filtrelenir.

### 4.3. Özet Akış

1. **Tüm zaman dilimlerini tara** → Her dilim için `GetAllCoinsRawMoveAnalysis` ile “X dk önceki koşullar + şimdiki getiri” hesaplanır.  
2. **Yükselenler** (actualReturnPct > 0) seçilir; bunların **momentum blend** ve **volatilite** dağılımından **minMom, maxMom, minVol, maxVol** üretilir.  
3. **Dinamik sorgu** bu aralıklarla saklanır (dilim bazında).  
4. **Canlı tarama** (`GetFastAlSatAnalysis`) çalışır; gelen coinlerin **momentumPct** ve **volatilityPct** değerleri bu aralığa göre filtrelenir/sıralanır.  
5. Açık pozisyonlar için **Kazanma %** 10 saniyede bir yine `GetFastAlSatAnalysis` (sadece ilgili semboller) ile güncellenir; bu da aynı canlı algoritmanın çıktısıdır.

---

## 5. Bakılması Gereken Değerler Özeti

| Aşama | Bakılan değerler |
|-------|-------------------|
| **Yükselenler araştırması (ham)** | priceAgo, currentPrice, actualReturnPct, momentum5mPct, momentum1mPct, volatilityPct, momentum1hPct, rationale |
| **Dinamik sorgu üretimi** | Kazananlarda: (momentum5mPct + momentum1mPct)/2, volatilityPct → P25–P75 aralığı |
| **Canlı tarama filtresi** | Canlıdaki momentumPct, volatilityPct → minMom–maxMom ve minVol–maxVol aralığına uyum |
| **Canlı algoritma çıktısı** | probUp30m, probDown30m, expectedUpPct, expectedDownPct, volatilityPct, momentumPct, rating (A/B/C) |

Bu yapı sayesinde “tarama yükselenleri neden yükseliyor?” sorusu, o anki momentum ve volatilite ile cevaplanıyor; aynı kriterler canlıda uygulanarak dinamik algoritma oluşuyor ve canlı listeye yansıyor.
