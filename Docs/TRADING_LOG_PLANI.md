# Alım / Satım / Kademe Loglama Planı

Bu doküman, TradingBot içinde **neden alındı**, **neden satıldı**, **kademeler değişti mi**, **SL/TP kaça çekildi ve sebebi** gibi tüm kararların tek bir log sayfasından takip edilebilmesi için planı ve teknik detayları tanımlar.

---

## 1. Amaç

- **Tek sayfadan takip:** Tüm alım, satım, kademe dolumu, SL/TP/trailing değişimleri ve “alım atlandı” gibi olaylar tek bir **Log** sayfasında listelenecek.
- **Sebep + hesaplama:** Her olay için **neden** (gerekçe) ve mümkünse **hesaplama detayı** (formül, girdiler, sonuç) kaydedilecek.
- **Filtreleme:** Sembol, olay tipi, tarih aralığı ile filtreleme yapılabilecek.

---

## 2. Olay Tipleri (EventType)

| Kod | Açıklama | Nerede tetiklenir |
|-----|----------|-------------------|
| **ALIM** | Market veya kademe 1 alımı yapıldı | OrderExecutor.ExecuteMarketOrderAsync (BUY), ExecuteLadderedOrderAsync (ilk kısım) |
| **ALIM_ATLANDI** | Otomatik alım yapılmadı (sebep ile) | CryptoAIService.TryAutoBuyAsync (PassesFilters=false, cooling-off, max pozisyon, günlük limit, drawdown, bakiye vb.) |
| **SATIM** | Pozisyon tamamen satıldı (SL / TP / Manuel) | OrderExecutor.ExecuteMarketOrderAsync (SELL) + TradeHistoryService.AddTrade |
| **KISMI_SATIM** | TP1 veya diğer kısmi satış | OrderExecutor.ExecutePartialSellAsync |
| **KADEME_DOLUMU** | Bekleyen limit emir doldu (2. veya 3. kademe) | OrderExecutor.ProcessPendingLadderOrdersAsync → UpdatePositionFromFill |
| **KADEME_LIMIT_GUNCELLEME** | Kademe limit fiyatı tarama sonrası güncellendi | OrderExecutor (pending order limit fiyat güncellemesi) |
| **SL_TP_ILK_ATAMA** | Pozisyona ilk SL/TP atandı | OrderExecutor.PlaceInitialSLTP (ladder ilk alım sonrası) |
| **SL_TP_TARAMA_GUNCELLEME** | Tarama sonrası SL/TP güncellendi (Trade Memory’a saygılı) | OrderExecutor.ApplySLTPRespectingMemory (Portfolio taraması) |
| **SL_TETIKLENDI** | Stop loss tetiklendi, satış emri verildi | PositionService.UpdatePositionsRiskAsync → onTrigger(..., "STOP_LOSS") |
| **TP_TETIKLENDI** | Take profit tetiklendi, satış emri verildi | PositionService.UpdatePositionsRiskAsync → onTrigger(..., "TAKE_PROFIT") |
| **TP1_KISMI_TETIKLENDI** | TP1 kısmi satış tetiklendi | PositionService.UpdatePositionsRiskAsync → onPartialTP1 |
| **TRAILING_GUNCELLEME** | Trailing stop yukarı çekildi | PositionService.UpdateTrailingStop |
| **KADEME_SL_TP_YENIDEN** | Kademe dolumunda ortalama girişe göre SL/TP yeniden hesaplandı | OrderExecutor.UpdatePositionFromFill (pos != null) |
| **TRADE_MEMORY_SNAPSHOT** | İlk emir hafızası (Trade Memory) alındı | PositionService.SetTradeSnapshotFromAnalysis |

---

## 3. Log Kaydı Yapısı (TradingLogEntry)

Her olay için tek bir kayıt; UI’da satır olarak gösterilir.

| Alan | Tip | Açıklama |
|------|-----|----------|
| Id | long | Benzersiz artan kimlik |
| TimestampUtc | DateTime | Olay zamanı (UTC) |
| UserId | string | Kullanıcı |
| EventType | string | Yukarıdaki olay tipi kodu |
| Symbol | string? | İlgili sembol (varsa) |
| **Title** | string | Kısa başlık (örn: "ALIM: BTCUSDT") |
| **Reason** | string? | Neden / gerekçe (alım neden yapıldı, satım neden, neden atlandı) |
| **CalculationSummary** | string? | Hesaplama özeti (formül + girdi + sonuç, tek metin) |
| **DetailJson** | string? | Seri JSON: eski/yeni değerler, sayısal parametreler |
| Side | string? | BUY / SELL / — |
| Quantity | decimal? | Miktar (alım/satım/kısmi) |
| Price | decimal? | Fiyat (giriş, çıkış, limit) |
| Price2, Price3 | decimal? | Kademe 2/3 limit fiyat (ilgili ise) |
| OldValue, NewValue | decimal? | Değişim olaylarında eski/yeni (SL, TP, trailing) |
| OldValueLabel, NewValueLabel | string? | Örn. "SL=45000", "SL=46000" |
| Rating | string? | AA/AAA vb. (alım anında) |
| Score | decimal? | Analiz skoru |
| PositionId | int? | İlgili pozisyon Id (varsa) |
| OrderId | int? | İlgili emir Id (varsa) |
| CloseReason | string? | SATIM/KISMI_SATIM için: STOP_LOSS, TAKE_PROFIT, TP1_PARTIAL, MANUAL |
| Extra | string? | Serbest metin (ek bağlam) |

**DetailJson** örnekleri:

- **ALIM:** `{"rationale":"...","score":85.2,"rating":"AA","recommendedQty":0.01,"qty1":0.004,"triggerSource":"BOT_DISCOVERED","sl":44000,"tp":52000}`
- **ALIM_ATLANDI:** `{"reason":"PassesFilters_false","rating":"B","score":62}`
- **KADEME_DOLUMU:** `{"stage":2,"fillPrice":43500,"avgEntryBefore":44000,"avgEntryAfter":43750,"newSL":43000,"newTP":44500,"formula":"avgEntry±k*ATR","k1":2,"k2":3}`
- **TRAILING_GUNCELLEME:** `{"oldSL":45000,"newSL":45500,"price":46000,"unrealizedPct":4.5,"activationPct":3}`

---

## 4. Hesaplama Detayları (Derin Log)

Aşağıdaki olaylarda **CalculationSummary** ve **DetailJson** mutlaka doldurulacak.

### 4.1 ALIM (İlk market veya kademe 1)

- **Reason:** analysis.Rationale + " | Rating: " + InstitutionalRating
- **Hesaplama:**
  - RecommendedQuantity = GetRiskPerTradeUsdtByNATR(nATR) / riskPerUnit; riskPerUnit = (Entry-SL) * qty
  - qty1 = RecommendedQuantity * LadderStage1QuantityRatio
  - SL/TP = analizden (PlaceInitialSLTP)
- **DetailJson:** rationale, score, rating, recommendedQty, qty1, triggerSource, sl, tp, atr

### 4.2 ALIM_ATLANDI

- **Reason:** Tek cümle (örn: "PassesFilters=false", "Cooling-off: son 60 dk kapanmış", "Max açık pozisyon (20) aşıldı", "Günlük zarar limiti aşıldı", "Kalan zarar bütçesi < risk per trade", "Drawdown limiti aşıldı")
- **DetailJson:** atlamaKodu, rating, score, openPositionCount, todayRealizedLoss, remainingBudget, vb.

### 4.3 SATIM (STOP_LOSS / TAKE_PROFIT / MANUAL)

- **Reason:** CloseReason (STOP_LOSS / TAKE_PROFIT / MANUAL)
- **Hesaplama:** RealizedPnL = (ExitPrice - EntryPrice) * Quantity - Commission; %
- **DetailJson:** entryPrice, exitPrice, quantity, realizedPnL, realizedPnLPercent, commission, duration

### 4.4 KISMI_SATIM (TP1_PARTIAL)

- **Reason:** "TP1 kısmi satış: fiyat >= InitialTakeProfitPrice, oran=%" + (PartialSellAtTP1Percent*100)
- **Hesaplama:** qtyToSell = Quantity * PartialSellAtTP1Percent; RealizedPnL bu miktar için
- **DetailJson:** quantitySold, remainingQty, initialTakeProfitPrice, partialPercent

### 4.5 KADEME_DOLUMU

- **Reason:** "Kademe N doldu. Yeni ortalama giriş ve SL/TP güncellendi (Trade Memory’a saygılı)."
- **Hesaplama:**
  - avgEntry = (qty1*price1 + qty2*price2) / (qty1+qty2)
  - ATR = pos.ATRAtOpen > 0 ? pos.ATRAtOpen : entry * LadderFillAtrFallbackPercent
  - newSL = avgEntry - k1*ATR, newTP = avgEntry + k2*ATR; Trade Memory varsa newSL = max(newSL, InitialStopLoss), newTP = max(newTP, InitialTakeProfitPrice)
- **DetailJson:** stage, fillPrice, avgEntryBefore, avgEntryAfter, newSL, newTP, initialSL, initialTP, formula, k1, k2, atr

### 4.6 KADEME_LIMIT_GUNCELLEME

- **Reason:** "Portfolio taraması: sinyal fiyatları değişti; Kademe 2/3 limit fiyat güncellendi."
- **DetailJson:** orderId, symbol, stage, oldLimitPrice, newLimitPrice, sourcePrices (liste)

### 4.7 SL_TP_ILK_ATAMA

- **Reason:** "İlk SL/TP analize göre atandı."
- **DetailJson:** sl, tp, atrAtOpen, analysisSl, analysisTp

### 4.8 SL_TP_TARAMA_GUNCELLEME

- **Reason:** "Tarama sonrası SL/TP güncellendi. Trade Memory: SL/TP aşağı çekilmedi."
- **DetailJson:** oldSL, newSL, oldTP, newTP, initialStopLoss, initialTakeProfitPrice, memoryRespected: true

### 4.9 SL_TETIKLENDI / TP_TETIKLENDI

- **Reason:** "Fiyat SL/TP seviyesine ulaştı. Satış emri verildi."
- **DetailJson:** triggerPrice, stopLoss veya takeProfit, positionId, quantity

### 4.10 TRAILING_GUNCELLEME

- **Reason:** "Kâr eşiği aşıldı; trailing stop yukarı çekildi. Floor = InitialStopLoss."
- **Hesaplama:** effectiveStop = GetEffectiveTrailingStop(price, InitialStopLoss); unrealizedPct >= TrailingActivationPercent
- **DetailJson:** oldSL, newSL, price, lastPeakPrice, unrealizedPct, activationPct, floorInitialSL

### 4.11 KADEME_SL_TP_YENIDEN

- UpdatePositionFromFill içinde SL/TP yeniden hesaplandığında; KADEME_DOLUMU ile birlikte zaten detay düşülebilir. İsterseniz ayrı event olarak da açılabilir (şimdilik KADEME_DOLUMU içinde tek kayıt yeterli).

### 4.12 TRADE_MEMORY_SNAPSHOT

- **Reason:** "İlk emir hafızası alındı: InitialSL, InitialTP, Rating, BOS/CHoCH/FVG, TP1 kısmi %."
- **DetailJson:** initialStopLoss, initialTakeProfitPrice, snapshotRating, partialSellAtTP1Percent, trendDirection

---

## 5. Servis: TradingLogService

- **Konum:** `MaskAL.Domain.TradingBot/Services/TradingLogService.cs`
- **Depolama:** Bellek (ConcurrentDictionary veya List + lock); kapasite sınırı (örn. son 50.000 kayıt), aşımda en eski silinir.
- **API:**
  - `void AddEntry(TradingLogEntry entry)` — thread-safe ekleme
  - `List<TradingLogEntry> GetEntries(string userId, DateTime? fromUtc, DateTime? toUtc, string? eventType, string? symbol, int skip, int take)` — filtreleme + sayfalama (en yeni başta)
  - `int GetCount(string userId, DateTime? fromUtc, DateTime? toUtc, string? eventType, string? symbol)` — toplam sayı (UI sayfalama için)

---

## 6. Model: TradingLogEntry

- **Konum:** `MaskAL.Domain.TradingBot/Models/TradingLogEntry.cs`
- Yukarıdaki alanların hepsi property olarak; DetailJson serileştirme için object veya string (UI’da parse edilebilir).

---

## 7. View: TradingBot/Log

- **Rota:** `/TradingBot/Log` (Index)
- **İçerik:**
  - Üstte filtreler: Tarih başlangıç/bitiş, Olay tipi (dropdown), Sembol (opsiyonel)
  - "Uygula" ile filtrele; sayfalama (örn. 50’şer kayıt)
  - Tablo: Tarih (yerel), Olay Tipi, Sembol, Başlık, Neden, Hesaplama Özeti, Eski→Yeni (varsa), Detay (açılır/kapanır veya modal)
  - "Detay" sütununda DetailJson güzelce formatlanmış gösterilebilir (JSON collapse/expand)

---

## 8. Enjeksiyon Noktaları (Özet)

| Dosya | Metod / Yer | EventType | Not |
|-------|--------------|-----------|-----|
| CryptoAIService | TryAutoBuyAsync: alım yapılmadan önce her return | ALIM_ATLANDI | Sebep + DetailJson |
| CryptoAIService | TryAutoBuyAsync: ExecuteLadderedOrderAsync başarılı sonrası | ALIM | Reason + calculation + DetailJson (OrderExecutor’dan da ALIM loglanabilir) |
| OrderExecutor | ExecuteMarketOrderAsync BUY başarılı | ALIM | triggerSource, rationale, quantity, price |
| OrderExecutor | ExecuteMarketOrderAsync SELL başarılı | SATIM | closeReason, entry, exit, qty, PnL |
| OrderExecutor | ExecutePartialSellAsync başarılı | KISMI_SATIM | closeReason TP1_PARTIAL, qty, price |
| OrderExecutor | ExecuteLadderedOrderAsync: PlaceInitialSLTP sonrası | SL_TP_ILK_ATAMA | sl, tp, atr |
| OrderExecutor | ExecuteLadderedOrderAsync: SetTradeSnapshotFromAnalysis (PositionService) sonrası | TRADE_MEMORY_SNAPSHOT | PositionService’te snapshot alındığında log |
| OrderExecutor | ProcessPendingLadderOrdersAsync: fill sonrası UpdatePositionFromFill | KADEME_DOLUMU | stage, fillPrice, avgEntry, newSL, newTP, formula |
| OrderExecutor | Pending order limit fiyat güncellemesi (UpdatePendingOrderPrices veya benzeri) | KADEME_LIMIT_GUNCELLEME | orderId, stage, oldLimit, newLimit |
| OrderExecutor | ApplySLTPRespectingMemory (tarama sonrası) | SL_TP_TARAMA_GUNCELLEME | old/new SL/TP, memory respected |
| PositionService | UpdatePositionsRiskAsync: onTrigger(pos, "STOP_LOSS") çağrılmadan hemen önce | SL_TETIKLENDI | pos, price |
| PositionService | UpdatePositionsRiskAsync: onTrigger(pos, "TAKE_PROFIT") çağrılmadan hemen önce | TP_TETIKLENDI | pos, price |
| PositionService | UpdatePositionsRiskAsync: onPartialTP1 çağrılmadan hemen önce | TP1_KISMI_TETIKLENDI | pos, qtyToSell, price |
| PositionService | UpdateTrailingStop: StopLoss güncellendiğinde | TRAILING_GUNCELLEME | oldSL, newSL, price, floor |
| PositionService | SetTradeSnapshotFromAnalysis | TRADE_MEMORY_SNAPSHOT | snapshot alanları |

Not: PositionService ve OrderExecutor’a TradingLogService bağımlılığı eklenir (constructor). CryptoAIService ve TradingBackgroundService scope içinde TradingLogService alır.

---

## 9. UI Tasarımı (Log sayfası)

- Mevcut TradingBot teması (Portfolio/Scanner ile uyumlu: koyu tema, quantum-card)
- Tablo: responsive, küçük ekranda yatay kaydırma
- "Hesaplama / Detay" sütunu: tooltip veya expand row ile DetailJson + CalculationSummary
- Olay tipine göre renk: ALIM yeşil, SATIM/KISMI_SATIM turuncu, SL_TETIKLENDI kırmızı, TP_TETIKLENDI yeşil, ALIM_ATLANDI gri, TRAILING_GUNCELLEME mavi vb.
- Export (opsiyonel): Son N kaydı CSV/JSON indir

---

## 10. Uygulama Sırası

1. **TradingLogEntry** model + **TradingLogService** (bellek, AddEntry, GetEntries, GetCount)
2. **Program.cs** veya DI: TradingLogService singleton kayıt
3. **TradingBotController**: Log action + GetLogEntries API (sayfalama + filtre)
4. **Views/TradingBot/Log.cshtml**: Filtreler + tablo + sayfalama
5. **Enjeksiyon:** Sırayla OrderExecutor, PositionService, CryptoAIService (ve gerekirse TradingBackgroundService) içinde ilgili noktalarda TradingLogService.AddEntry çağrıları

Bu plan ile tüm alım/satım, kademe ve SL/TP/trailing kararları tek sayfadan takip edilebilir; hesaplama ve sebep bilgisi derin seviyede loglanır.

---

## 11. Yapılan Uygulama (Log sayfası çalışır hale getirme)

- **Log sayfası (Views/TradingBot/Log.cshtml):**
  - Fetch hata kontrolü: `r.ok` kontrolü, sunucu hatası mesajı, boş kayıt mesajı ("Filtreye uyan kayıt yok…") gösterimi.
  - `calculationSummary` null güvenliği.
  - Tarih filtresi: `datetime-local` değeri try/catch ile ISO string'e çevriliyor.
  - Olay tipi listesine **KADEME_SL_TP_YENIDEN** eklendi.
- **GetLogEntries API (TradingBotController):**
  - `fromUtc` / `toUtc` query parametreleri string olarak alınıp `DateTime.TryParse` ile parse ediliyor (tüm tarayıcı/kültürde filtreleme çalışır).
- **TradingLogService.AddEntry çağrıları (log verisi dolar):**
  - **OrderExecutor:** ALIM (market BUY), SATIM (tam kapanış, CloseReason ile), KISMI_SATIM (TP1_PARTIAL dahil), KADEME_DOLUMU (UpdatePositionFromFill), KADEME_LIMIT_GUNCELLEME (ApplyAnalysisToPendingOrders), SL_TP_ILK_ATAMA (PlaceInitialSLTP), SL_TP_TARAMA_GUNCELLEME (ApplySLTPRespectingMemory).
  - **PositionService:** SL_TETIKLENDI, TP_TETIKLENDI, TP1_KISMI_TETIKLENDI, TRAILING_GUNCELLEME, TRADE_MEMORY_SNAPSHOT (SetTradeSnapshotFromAnalysis).
  - **CryptoAIService:** ALIM_ATLANDI (PassesFilters=false, geçersiz SL/TP, zaten açık pozisyon, cooling-off, max pozisyon, günlük limit, kalan bütçe, drawdown limiti).
- **Menü:** _Layout.cshtml içinde "Alım/Satım Log" linki TradingBot altında mevcut; Log sayfası `/TradingBot/Log` üzerinden açılır.
