# Dinamik Algoritma — Alım/Satım Botu Dokümantasyonu

Bu belge, **Hızlı Al Sat Analizi** sayfasındaki dinamik algoritmanın veri kaynakları, hesaplama mantığı ve alım kriterlerini açıklar. Tüm mantık `HizliAlSatAnalizi.cshtml` içinde JavaScript olarak yer alır.

---

## 1. Veri nereden geliyor? (Hangi sayfa / API)

| Veri | Kaynak | Açıklama |
|------|--------|----------|
| **Kazanan listesi (allTimeWinnersByMinutes)** | **TradingBot/GetAllCoinsRawMoveAnalysis** (POST) | Her zaman dilimi (5, 10, 15, 30, 45, 60 dk) için “X dk önce fiyat + momentum + volatilite” analizi. "Tüm zaman dilimlerini tara" butonu veya SignalR `ReceiveRawMarketMoveItem` ile doldurulur. |
| **Dinamik sorgu (dynamicQueryByMinutes)** | **buildDynamicQueryFromWinners()** | Kazanan listesindeki **actualReturnPct > 0** olan kayıtlardan Mom/Vol aralıkları (minMom, maxMom, minVol, maxVol) hesaplanır. Sayfa içi, API değil. |
| **Canlı fırsatlar (opportunities)** | **TradingBot/GetFastAlSatAnalysis** (POST) | Alım adayı coinler: `windowMinutes` (5–60) ile çağrılır; probUp30m, probDown30m, expectedUpPct, rating, momentumPct, volatilityPct, currentPrice vb. döner. |
| **Canlı fiyat** | **Binance WebSocket** (@ticker stream) | opportunities içindeki fiyatlar milisaniye seviyesinde güncellenir. |

**Özet:**  
- **Ne “alınıyor”?** → Backend’den **coin listesi ve her coin için algoritma çıktıları** (çıkış/düşüş ihtimali, momentum, volatilite, rating).  
- **Hangi “sayfa”?** → Tek sayfa: **Hızlı Al Sat Analizi** (TradingBot). Veri: **GetAllCoinsRawMoveAnalysis** (dinamik aralık) + **GetFastAlSatAnalysis** (canlı alım adayları) + **Binance WS** (fiyat).

---

## 2. Dinamik sorgu nasıl üretiliyor?

Sadece **kazanan** (gerçek getiri > 0) kayıtlar kullanılır. Her **dilim** (5, 10, 15, 30, 45, 60 dk) için ayrı aralık hesaplanır.

### 2.1 buildDynamicQueryFromWinners(winners, filterMinutes)

```javascript
// Kazananlar: actualReturnPct > 0
var win = base.filter(function (w) { return (w.actualReturnPct != null ? Number(w.actualReturnPct) : 0) > 0; });
if (win.length === 0) return null;

// Momentum blend = (momentum5mPct + momentum1mPct) / 2
var momBlends = win.map(function (w) {
    var m5 = w.momentum5mPct != null ? Number(w.momentum5mPct) : 0;
    var m1 = w.momentum1mPct != null ? Number(w.momentum1mPct) : 0;
    return (m5 + m1) / 2;
});
var vols = win.map(function (w) { return w.volatilityPct != null ? Number(w.volatilityPct) : 0; });

// Yüzdelikler (P25, P75 kullanılıyor; pad = 0.2)
function p(arr, q) { var s = arr.slice().sort(function (a, b) { return a - b; }); var i = (q / 100) * (s.length - 1); return s[Math.floor(i)] || 0; }
var momP25 = p(momBlends, 25), momP75 = p(momBlends, 75);
var volP25 = p(vols, 25), volP75 = p(vols, 75);
var pad = 0.2;
var minMom = momP25 - pad, maxMom = momP75 + pad;
var minVol = Math.max(0, volP25 - pad), maxVol = volP75 + pad;

return { minMom, maxMom, minVol, maxVol, winnerCount: win.length, ... };
```

**Çıktı:** O dilim için **momentum** ve **volatilite** yüzde aralıkları. Canlıdaki bir coin ancak bu aralıkta ise “dinamik kriteri geçiyor” kabul edilir.

---

## 3. Sembol için en iyi dilim: getBestTimeframeForSymbol(symbol)

Bot alım yaparken her coin için **hangi zaman diliminde** (5–60 dk) işlem açılacağına buna göre karar verir.

- Sadece **seçili (tikli) dilimler** ve **allTimeWinnersByMinutes[minutes]** dolu olanlar dikkate alınır.
- O sembolün ilgili dilimdeki **kazanan** kaydına bakılır: `actualReturnPct`, momentum blend, volatilite.
- Bu değerler o dilimin **dynamicQueryByMinutes[minutes]** aralığında mı diye kontrol edilir.
- Skor: `ret * 10 + (aralıkta ise 8) + (ret > 0 ise 5)`. **En yüksek skoru veren dilim** “en iyi dilim” olur.

```javascript
function getBestTimeframeForSymbol(symbol) {
    var allowed = getMockAllowedTimeframes(); // checkbox’tan seçili dilimler
    var bestTf = allowed.indexOf(liveDisplayTimeframe) >= 0 ? liveDisplayTimeframe : (allowed[0] || 30);
    var bestScore = -1e9;
    for (var m = 0; m < allowed.length; m++) {
        var minutes = allowed[m];
        var bucket = allTimeWinnersByMinutes[minutes];
        if (!bucket || !bucket.length) continue;
        var q = dynamicQueryByMinutes[minutes];
        if (!q) continue;
        var item = bucket.find(function (w) { return w.symbol === symbol; });
        if (!item) continue;
        var ret = item.actualReturnPct != null ? Number(item.actualReturnPct) : 0;
        var mom5 = item.momentum5mPct != null ? Number(item.momentum5mPct) : 0;
        var mom1 = item.momentum1mPct != null ? Number(item.momentum1mPct) : 0;
        var blend = (mom5 + mom1) / 2;
        var vol = item.volatilityPct != null ? Number(item.volatilityPct) : 0;
        var inRange = blend >= q.minMom && blend <= q.maxMom && vol >= q.minVol && vol <= q.maxVol;
        var score = ret * 10 + (inRange ? 8 : 0) + (ret > 0 ? 5 : 0);
        if (score > bestScore) { bestScore = score; bestTf = minutes; }
    }
    return bestTf;
}
```

---

## 4. “Dinamik AL” tespiti: getDynamicAlCount(symbol)

Bir sembol **kaç farklı zaman diliminde** “kazanan” (actualReturnPct > 0) olarak görünmüşse sayar. **≥ 2** ise “Dinamik AL tespit edildi” kabul edilir ve skora **+25** eklenir.

```javascript
function getDynamicAlCount(symbol) {
    if (!symbol) return 0;
    var count = 0;
    LOOKBACKS.forEach(function (m) {
        var bucket = allTimeWinnersByMinutes[m];
        if (!Array.isArray(bucket)) return;
        var hasWinner = bucket.some(function (w) {
            return (w.symbol || '') === symbol && (w.actualReturnPct != null ? Number(w.actualReturnPct) : 0) > 0;
        });
        if (hasWinner) count++;
    });
    return count;
}
```

---

## 5. Beklenen getiri skoru: getMockExpectedValueScore(o)

Alım adayı `o` (opportunity) için tek bir skor üretilir. **Neye göre alım** sorusunun merkezi burasıdır.

```javascript
function getMockExpectedValueScore(o) {
    var pu = (o.probUp30m != null ? Number(o.probUp30m) : 0) / 100;
    var pd = (o.probDown30m != null ? Number(o.probDown30m) : 0) / 100;
    var eu = o.expectedUpPct != null ? Number(o.expectedUpPct) : 0;
    var ed = o.expectedDownPct != null ? Number(o.expectedDownPct) : 0;
    var ev = pu * eu - pd * ed;
    var rating = (o.rating || 'C');
    var ratingBonus = (rating === 'A' ? 15 : rating === 'B' ? 8 : 0);
    var tespitBonus = (getDynamicAlCount(o.symbol) >= 2) ? 25 : 0;
    return ev + (o.probUp30m || 0) * 0.1 + ratingBonus + tespitBonus;
}
```

- **probUp30m, probDown30m, expectedUpPct, expectedDownPct** → GetFastAlSatAnalysis (canlı analiz) çıktıları.
- **rating** → Yine canlı analizden (A/B/C).
- **Dinamik AL** → allTimeWinnersByMinutes’tan; ≥2 dilimde kazanan ise +25.

---

## 6. Alım koşulları (tryMockBuy) — Neye göre alım yapıyor?

Bot her tetiklenmede (tick) **opportunities** listesini bu kurallara göre filtreler; geçenleri **skora göre** sıralar ve **en fazla 1 yeni pozisyon** açar.

### 6.1 Elenenler

- **Stablecoin / düşük vol:**  
  - Sembol USDC, FDUSD, XUSD, TUSD, BUSD, DAI, USDP, FRAX içeriyorsa **alım yok**.  
  - Fiyat 0,99–1,01 $ aralığındaysa **alım yok**.
- **Cooldown:** Son 15 dakikada bu sembol kapanmışsa **alım yok**.
- **Düşüş ihtimali:** `probDown30m > 50` ise **alım yok**.
- **Çıkış ihtimali:**  
  - Genel: `probUp30m < 55` ise **alım yok**.  
  - 5 dk: `probUp30m < 60` ise **alım yok**.  
  - 15 dk: `probUp30m < 58` ise **alım yok**.
- **Rating:** A veya B (veya C’ye izin verilmişse C).
- **Volatilite:** `volatilityPct < 0.05` ise **alım yok**.
- **Dinamik aralık (varsa):** Seçilen **bestTf** için `dynamicQueryByMinutes[bestTf]` veya `dynamicLiveQuery` var ise:  
  - `momentumPct` ∈ [minMom, maxMom]  
  - `volatilityPct` ∈ [minVol, maxVol]  
  olmalı; değilse **alım yok**.
- **Skor eşiği:**  
  - 5 dk: skor < 42 ise **alım yok**.  
  - 15 dk: skor < 41 ise **alım yok**.  
  - Diğer: skor < 40 ise **alım yok**.

### 6.2 Sıralama ve miktar

- Kalan adaylar **getMockExpectedValueScore** ile hesaplanan skora göre **büyükten küçüğe** sıralanır.
- **Sembol başına** en fazla 1 açık pozisyon.
- **Alım tutarı:** getMockSuggestedAmountUsd(o, score) ile hesaplanır; hisse başı limit ve bakiye × 0,95 aşılmaz, en az 50 $.

### 6.3 Sabit parametreler (sayfa içi)

```javascript
var mockMinProbUpToBuy = 55;
var mockMaxProbDownToBuy = 50;
var mockMinScoreToBuy = 40;
var mockSymbolCooldownMinutes = 15;
// 5 dk: minProbUp 60, minScore 42
// 15 dk: minProbUp 58, minScore 41
```
 
---

## 7. Canlı listeye dinamik filtrenin uygulanması (applyDynamicQueryToLive)

Canlı tabloda hangi coinlerin “aralıkta” gösterileceği ve sıralaması:

- **query:** dynamicLiveQuery veya seçilen dilimin dynamicQueryByMinutes[minutes].
- Her coin için merkeze (centerMom, centerVol) uzaklık hesaplanır; aralıkta olanlar filtrelenir, olanlar merkeze yakınlığa göre sıralanır.

```javascript
function applyDynamicQueryToLive(opps, query) {
    if (!query || !opps || opps.length === 0) return opps;
    var centerMom = (query.minMom + query.maxMom) / 2, centerVol = (query.minVol + query.maxVol) / 2;
    var withScore = opps.map(function (o) {
        var mom = o.momentumPct != null ? Number(o.momentumPct) : 0;
        var vol = o.volatilityPct != null ? Number(o.volatilityPct) : 0;
        o._dynamicScore = -Math.sqrt(Math.pow(mom - centerMom, 2) + Math.pow(vol - centerVol, 2));
        var inRange = mom >= query.minMom && mom <= query.maxMom && vol >= query.minVol && vol <= query.maxVol;
        return { o: o, inRange: inRange };
    });
    var filtered = withScore.filter(function (x) { return x.inRange; }).map(function (x) { return x.o; });
    if (filtered.length > 0) return filtered.sort(function (a, b) { return (a._dynamicScore || 0) - (b._dynamicScore || 0); });
    return withScore.map(function (x) { return x.o; }).sort(function (a, b) { return (a._dynamicScore || 0) - (b._dynamicScore || 0); });
}
```

---

## 8. Özet: Neye göre hangi sayfadan ne alıyor?

| Ne | Nereden | Kullanım |
|----|--------|----------|
| Zaman dilimi bazlı “kazanan” listesi | **GetAllCoinsRawMoveAnalysis** (TradingBot) | Dinamik Mom/Vol aralığı (buildDynamicQueryFromWinners) + en iyi dilim (getBestTimeframeForSymbol) + Dinamik AL sayısı (getDynamicAlCount). |
| Dinamik Mom/Vol aralıkları | **buildDynamicQueryFromWinners** (sayfa içi) | Alımda: momentum/vol bu aralıkta mı; canlı tabloda: filtre ve sıralama. |
| Canlı alım adayları (probUp, rating, momentum, vol, fiyat) | **GetFastAlSatAnalysis** (TradingBot) | tryMockBuy’da tüm filtreler ve skor (getMockExpectedValueScore) bu veri üzerinden. |
| Anlık fiyat | **Binance WebSocket** | opportunities.currentPrice güncellemesi; K/Z ve satış mantığı. |

**Alım özeti:**  
Bot, **GetFastAlSatAnalysis** ile gelen coin listesini; **GetAllCoinsRawMoveAnalysis** ile üretilen dinamik aralıklara, skor eşiklerine, stablecoin/cooldown/vol/probDown/probUp/rating kurallarına göre filtreler. En yüksek **beklenen getiri skoru**na sahip, limitleri aşmayan ilk uygun coin’den **her tick’te en fazla 1 alım** yapar.

---

## 9. İlgili tam kod blokları (HizliAlSatAnalizi.cshtml’den)

### 9.1 Değişkenler (dinamik / mock)

```javascript
var LOOKBACKS = [5, 10, 15, 30, 45, 60];
let allTimeWinners = [];
let allTimeWinnersByMinutes = {};  // { 5: [], 10: [], ... }
let dynamicQueryByMinutes = {};    // { 5: { minMom, maxMom, minVol, maxVol, ... }, ... }
let dynamicLiveQuery = null;
let opportunities = [];

var mockMinProbUpToBuy = 55;
var mockMaxProbDownToBuy = 50;
var mockMinScoreToBuy = 40;
var mockSymbolCooldownMinutes = 15;
var mockSymbolCooldownUntil = {};
```

### 9.2 buildDynamicQueryFromWinners (tam)

```javascript
function buildDynamicQueryFromWinners(winners, filterMinutes) {
    var base = (winners || []);
    if (filterMinutes != null) base = base.filter(function (w) { return w.lookbackMinutes === filterMinutes; });
    var win = base.filter(function (w) { return (w.actualReturnPct != null ? Number(w.actualReturnPct) : 0) > 0; });
    if (win.length === 0) return null;
    var momBlends = win.map(function (w) {
        var m5 = w.momentum5mPct != null ? Number(w.momentum5mPct) : 0;
        var m1 = w.momentum1mPct != null ? Number(w.momentum1mPct) : 0;
        return (m5 + m1) / 2;
    });
    var vols = win.map(function (w) { return w.volatilityPct != null ? Number(w.volatilityPct) : 0; });
    function p(arr, q) { var s = arr.slice().sort(function (a, b) { return a - b; }); var i = (q / 100) * (s.length - 1); return s[Math.floor(i)] || 0; }
    var momP25 = p(momBlends, 25), momP75 = p(momBlends, 75);
    var volP25 = p(vols, 25), volP75 = p(vols, 75);
    var pad = 0.2;
    var minMom = momP25 - pad, maxMom = momP75 + pad, minVol = Math.max(0, volP25 - pad), maxVol = volP75 + pad;
    return { minMom: minMom, maxMom: maxMom, minVol: minVol, maxVol: maxVol, winnerCount: win.length };
}
```

### 9.3 getBestTimeframeForSymbol (tam)

```javascript
function getBestTimeframeForSymbol(symbol) {
    var allowed = getMockAllowedTimeframes();
    var bestTf = allowed.indexOf(liveDisplayTimeframe) >= 0 ? liveDisplayTimeframe : (allowed[0] || 30);
    var bestScore = -1e9;
    for (var m = 0; m < allowed.length; m++) {
        var minutes = allowed[m];
        var bucket = allTimeWinnersByMinutes[minutes];
        if (!bucket || !bucket.length) continue;
        var q = dynamicQueryByMinutes[minutes];
        if (!q) continue;
        var item = bucket.find(function (w) { return w.symbol === symbol; });
        if (!item) continue;
        var ret = item.actualReturnPct != null ? Number(item.actualReturnPct) : 0;
        var mom5 = item.momentum5mPct != null ? Number(item.momentum5mPct) : 0;
        var mom1 = item.momentum1mPct != null ? Number(item.momentum1mPct) : 0;
        var blend = (mom5 + mom1) / 2;
        var vol = item.volatilityPct != null ? Number(item.volatilityPct) : 0;
        var inRange = blend >= q.minMom && blend <= q.maxMom && vol >= q.minVol && vol <= q.maxVol;
        var score = ret * 10 + (inRange ? 8 : 0) + (ret > 0 ? 5 : 0);
        if (score > bestScore) { bestScore = score; bestTf = minutes; }
    }
    return bestTf;
}
```

### 9.4 getDynamicAlCount (tam)

```javascript
function getDynamicAlCount(symbol) {
    if (!symbol) return 0;
    var count = 0;
    LOOKBACKS.forEach(function (m) {
        var bucket = allTimeWinnersByMinutes[m];
        if (!Array.isArray(bucket)) return;
        var hasWinner = bucket.some(function (w) {
            return (w.symbol || '') === symbol && (w.actualReturnPct != null ? Number(w.actualReturnPct) : 0) > 0;
        });
        if (hasWinner) count++;
    });
    return count;
}
```

### 9.5 getMockExpectedValueScore (tam)

```javascript
function getMockExpectedValueScore(o) {
    var pu = (o.probUp30m != null ? Number(o.probUp30m) : 0) / 100;
    var pd = (o.probDown30m != null ? Number(o.probDown30m) : 0) / 100;
    var eu = o.expectedUpPct != null ? Number(o.expectedUpPct) : 0;
    var ed = o.expectedDownPct != null ? Number(o.expectedDownPct) : 0;
    var ev = pu * eu - pd * ed;
    var rating = (o.rating || 'C');
    var ratingBonus = (rating === 'A' ? 15 : rating === 'B' ? 8 : 0);
    var tespitBonus = (getDynamicAlCount(o.symbol) >= 2) ? 25 : 0;
    return ev + (o.probUp30m || 0) * 0.1 + ratingBonus + tespitBonus;
}
```

### 9.6 isStablecoinOrLowVol (tam)

```javascript
function isStablecoinOrLowVol(symbol, price) {
    if (!symbol || typeof symbol !== 'string') return false;
    var s = symbol.toUpperCase();
    if (/USDC|FDUSD|XUSD|TUSD|BUSD|DAI|USDP|FRAX/i.test(s)) return true;
    var p = Number(price);
    if (!isNaN(p) && p >= 0.99 && p <= 1.01) return true;
    return false;
}
```

### 9.7 tryMockBuy — alım filtresi döngüsü (özet)

```javascript
opportunities.forEach(function (o) {
    if (isStablecoinOrLowVol(o.symbol, o.currentPrice)) return;
    if (mockSymbolCooldownUntil[o.symbol] && now < mockSymbolCooldownUntil[o.symbol]) return;
    var pd = o.probDown30m != null ? Number(o.probDown30m) : 0;
    if (pd > mockMaxProbDownToBuy) return;
    var pu = o.probUp30m != null ? Number(o.probUp30m) : 0;
    if (pu < mockMinProbUpToBuy || !okRating) return;
    var bestTf = getBestTimeframeForSymbol(o.symbol);
    var minProbUp = (bestTf === 5 ? 60 : bestTf === 15 ? 58 : mockMinProbUpToBuy);
    if (pu < minProbUp) return;
    var vol = o.volatilityPct != null ? Number(o.volatilityPct) : 0;
    if (vol < 0.05) return;
    if (hasAnyQuery && q) {
        var mom = o.momentumPct != null ? Number(o.momentumPct) : 0;
        if (mom < q.minMom || mom > q.maxMom || vol < q.minVol || vol > q.maxVol) return;
    }
    var score = getMockExpectedValueScore(o);
    var minScore = (bestTf === 5 ? 42 : bestTf === 15 ? 41 : mockMinScoreToBuy);
    if (score < minScore) return;
    bullish.push({ o: o, bestTf: bestTf, score: score });
});
bullish.sort(function (a, b) { return (b.score || 0) - (a.score || 0); });
// En fazla 1 pozisyon/tick, sembol başına 1 açık; amountUsd = getMockSuggestedAmountUsd(o, score) ile
```

### 9.8 Veri doldurma: Tüm dilimler tara

```javascript
// POST /TradingBot/GetAllCoinsRawMoveAnalysis { lookbackMinutes: 5|10|15|30|45|60 }
fetch('/TradingBot/GetAllCoinsRawMoveAnalysis', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ lookbackMinutes: minutes })
})
.then(function (res) { return res.json(); })
.then(function (data) {
    if (data.success && Array.isArray(data.results)) {
        var bucket = data.results.map(function (r) { return Object.assign({}, r, { lookbackMinutes: minutes }); });
        allTimeWinnersByMinutes[minutes] = bucket;
        dynamicQueryByMinutes[minutes] = buildDynamicQueryFromWinners(bucket, null);
    }
});
```

### 9.9 Canlı fırsatlar: GetFastAlSatAnalysis

```javascript
// POST /TradingBot/GetFastAlSatAnalysis { windowMinutes: 5|10|15|30|45|60 }
fetch('/TradingBot/GetFastAlSatAnalysis', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ windowMinutes: liveWindow })
})
.then(...)
.then(function (result) {
    if (data.success && Array.isArray(data.results)) {
        data.results.forEach(function (item) { addOrUpdateOpportunity(item); });
        // opportunities güncellenir
    }
});
```

---

*Belge, HizliAlSatAnalizi.cshtml içindeki dinamik algoritma koduna göre oluşturulmuştur.*
