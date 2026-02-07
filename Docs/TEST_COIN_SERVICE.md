# Test Coin Servisi — Sanal Coin ile Al/Sat ve Kar Testi

Bu belge, **sanal test coin (TESTUSDT)** ile Portfolio alımının nasıl tetiklendiğini, fiyatın nasıl hareket ettiğini ve docs’taki alım kriterleriyle uyumunu açıklar.

---

## 1. Amaç

- **Gerçek parite kullanmadan** kademeli alım (Ladder) ve Portfolio akışını test etmek.
- Alımın **docs’taki kurallara** (SCANNER_PORTFOLIO_ALIM_KURALLARI, TRADINGBOT_SCANNER_PORTFOLIO_ANALIZ_RAPORU) uygun tetiklenmesini sağlamak.
- Test coin fiyatının **gerçek verilere benzer** (rastgele yürüyüş) hareket etmesi; böylece SL/TP ve kar/zarar testi yapılabilmesi.

---

## 2. Test Coin Özellikleri

| Özellik | Değer |
|--------|--------|
| **Sembol** | `TESTUSDT` |
| **Fiyat kaynağı** | **BTC/USDT** fiyatı ve 24s hacmi baz alınır: `TestCoinSeederHostedService` her ~30 sn BTC ticker çeker, `TestCoinService.UpdateFromBtc(btcPrice, btcVolume24h)` ile baz fiyat güncellenir. TEST fiyatı = BTC/10000 civarı + hacim/hareket gürültüsü; her `GetPrice()` çağrısında ek rastgele yürüyüş uygulanır. |
| **Min/Max fiyat** | 0,10 – 100 (sınırsız drift engellenir). |
| **Order book** | Sentetik (dekoratör): mevcut fiyat etrafında bid/ask; spread/likidite simülasyonu geçer. |

Böylece test coin hareketi **gerçek BTC grafiği ve 24s hacmine** göre simüle edilir; kar/zarar testi daha gerçekçi olur.

---

## 3. Alım Kriterleri (Docs Uyumu)

Bot, **yalnızca AA veya AAA** ve **PassesFilters = true** olduğunda otomatik alım yapar (SCANNER_PORTFOLIO_ALIM_KURALLARI). Test coin için oluşturulan **sentetik analiz** bu kriterlere uyacak şekilde ayarlanmıştır:

| Alan | Değer | Açıklama |
|------|--------|----------|
| **InstitutionalRating** | AA | Otomatik alım için geçerli. |
| **PassesFilters** | true | EV > 0, R² ≥ 0,65, SL/TP > 0 vb. |
| **Score** | 78 | AA için ≥ 75. |
| **R2** | 0,68 | ≥ 0,65. |
| **ExpectedValue** | 0,0025 | > 0. |
| **StopLoss / TakeProfit** | ATR tabanlı | K1Min/K2Normal ile hesaplanır; gerekirse fallback %2. |
| **Score1h / Score4h** | 70 / 72 | Çok zaman dilimi koşulu (≥ 65). |
| **IsAboveCloud / IsAboveCloud4h** | true | Bulut üstü koşulları. |
| **ADX** | 22 | AA için trend gücü (≥ 20). |

Bu sayede “Test coinlerini al” tetiklemesi, **TradingBot/Portfolio** tarafındaki **kademeli alım (ExecuteLadderedOrderAsync)** ile aynı kuralları kullanır; fark, sinyalin gerçek Scanner yerine test coin analizinden gelmesidir.

---

## 4. Akış

1. **Test Sayfamız** (`/TradingBot/TestCoin`):  
   - TESTUSDT anlık fiyatı gösterilir (Coin Data Servisi veya doğrudan fiyat API’si ile).  
   - **“Test coinlerini al”** butonu: `POST /TradingBot/AutoTrade` body: `{ "symbol": "TESTUSDT", "quantity": 1 }`.

2. **TradingBotController.AutoTrade**:  
   - `request.Symbol == "TESTUSDT"` ise **sentetik analiz** `BuildTestCoinAnalysis()` ile üretilir (mevcut test coin fiyatı kullanılır).  
   - Diğer semboller için mevcut mantık (cache’ten sinyal) aynen çalışır.

3. **ExecuteLadderedOrderAsync**:  
   - Test coin analizi ile çağrılır; **fiyat ve order book** TESTUSDT için `TestCoinAwareBinanceDecorator` üzerinden gelir (sentetik fiyat + sentetik order book).

4. **Portfolio**:  
   - Pozisyon açılır; **güncel fiyat** yine decorator üzerinden TESTUSDT için sentetik fiyat olur.  
   - SL/TP ve trailing stop, GetPortfolio / risk güncellemelerinde bu fiyata göre çalışır.  
   - Fiyat rastgele yürüyüşle değiştiği için **kar/zarar testi** yapılabilir.

---

## 5. Teknik Bileşenler

- **TestCoinService** (`MaskAl_UI/Services/TestCoinService.cs`):  
  - `GetPrice()`: anlık fiyat + hafif rastgele hareket.  
  - `PeekPrice()`: hareket uygulamadan fiyat.  
  - `Reset(decimal?)`, `SeedFromRealPrice(decimal)`: sıfırlama / gerçek fiyattan tohumlama.

- **TestCoinAwareBinanceDecorator** (`MaskAl_UI/Services/TestCoinAwareBinanceDecorator.cs`):  
  - `IBinanceRestClient` implementasyonu.  
  - Sembol `TESTUSDT` ise: `GetPriceAsync`, `GetOrderBookAsync`, `Get24hTickerAsync(symbol)`, `GetKlinesAsync` sentetik veri döner.  
  - Diğer semboller: gerçek `BinanceRestClient`’a yönlendirilir.

- **Program.cs**:  
  - `BinanceRestClient` typed client olarak kayıtlı.  
  - `TestCoinService` singleton.  
  - `IBinanceRestClient` = `TestCoinAwareBinanceDecorator(inner, testCoinService)`.

Böylece PositionService, OrderExecutor ve GetPortfolio gibi tüm fiyat/order book isteği yapan kodlar TESTUSDT için otomatik olarak sentetik veriyi kullanır.

---

## 6. Test Coin Veri API’si (tüm teknik değerler)

**GET** `/TradingBot/TestCoinData` — TESTUSDT için Scanner modal ile **aynı yapıdaki** tüm teknik değerleri döndürür.

Dönen alanlar (camelCase): `symbol`, `score`, `institutionalRating`, `r2`, `ev`, `kelly`, `score1m`, `score5m`, `score1h`, `score4h`, `adx`, `nATR`, `zScore`, `passesFilters`, `stopLoss`, `takeProfit`, `currentPrice`, `execType`, `isAboveCloud`, `isAboveCloud4h`, `regimeType`, `hasBOS`, `hasCHoCH`, `hasFVG`, `hasOrderBlock`, `isTradeable`, `rejectReason`, `suggestedEntryType`, `riskScore`, `volatilityScore`, `liquidityScore`, `trendStrengthScore`, `ladderStagePrices`, `rationaleSummary`, `rationale`, `analyzedAt`.

Örnek: `GET /TradingBot/TestCoinData` → JSON (success, symbol, score, institutionalRating, …).

---

## 7. Test Sayfası ve Portfolio Linki

- **View:** `Views/TradingBot/TestCoin.cshtml` (“Test Sayfamız”).  
- **Sidebar:** Kripto & Algoritmik Trade altında **Test Sayfamız** linki.  
- **“Test coinlerini al”** sonrası başarılı yanıtta kullanıcı **TradingBot/Portfolio** sayfasına yönlendirilir; isteğe bağlı `#all` ile tüm pozisyonlar görüntülenebilir.

---

## 8. Özet

- **TESTUSDT** sanal bir coin’dir; fiyatı **BTC/USDT grafiği ve 24s hacmi** baz alınarak simüle edilir (`TestCoinSeederHostedService` + `TestCoinService.UpdateFromBtc`), üzerine rastgele yürüyüş uygulanır.  
- **Docs’taki alım kriterleri** (AA, PassesFilters, SL/TP) sentetik analiz ile sağlanır; “Test coinlerini al” ile **Portfolio kademeli alımı** tetiklenir.  
- **GET /TradingBot/TestCoinData** ile TESTUSDT’ye ait tüm teknik değerler (AI Puanı, Derece, R², EV, Kelly, skorlar, ADX, nATR, SL/TP, kademe, gerekçe vb.) tek istekte alınabilir.  
- Alım sonrası pozisyon Portfolio’da görünür; fiyat BTC’ye göre hareket ettiği için **al/sat ve kar testi** gerçekçi şekilde yapılabilir.
