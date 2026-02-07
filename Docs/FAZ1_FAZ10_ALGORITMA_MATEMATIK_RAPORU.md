# FAZ 1–10 Algoritma ve Matematiksel Hesaplama Raporu

Bu rapor, TradingBot modülünde **FAZ 1 ile FAZ 10** arasında kullanılan tüm algoritma, matematiksel hesaplama ve kurumsal kuralların dosya bazında özetini içerir.

---

## 1. Genel Mimarî

| FAZ | Konu | Ana Dosyalar |
|-----|------|--------------|
| 1 | UI / Portföy görüntüleme | Portfolio.cshtml |
| 2 | Sabitler, doğrulama, yapılandırma | TradingBotConstants.cs, TradingBotOptions.cs, TradingBotOptionsValidator.cs, appsettings.json |
| 3 | Teknik gösterge hesapları | TechnicalIndicators.cs |
| 4 | Order Block, FVG, SMC yapıları | TradingBotConstants.cs, TechnicalIndicators.cs, CoinAnalyzer.cs |
| 5 | Stop Loss / Take Profit, Trailing Stop | TradingBotConstants.cs, CoinAnalyzer.cs, Position.cs, PositionService.cs |
| 6 | OTE kademeli emir motoru | TradingBotConstants.cs, OrderExecutor.cs, PositionService.cs |
| 7 | Arka plan tarama ve çalıştırma | TradingBotOptions.cs, TradingBackgroundService.cs, TradingBotController.cs, Program.cs |
| 8 | Risk yönetimi çekirdeği | TradingBotConstants.cs, CoinAnalyzer.cs, PositionService.cs |
| 9 | Skorlama, kurumsal rating, filtreler | CoinAnalyzer.cs, TechnicalIndicators.cs, TradingBotConstants.cs, CryptoAIService.cs, CoinAnalysis.cs |
| 10 | Pozisyon boyutlama, günlük limit, audit | TradingBotConstants.cs, TradeHistoryService.cs, PositionService.cs, CoinAnalyzer.cs |

---

## 2. TradingBotConstants.cs — Sabitler ve Formüller

### 2.1 Geçerli aralıklar (clamp)
- **Skor:** [0, 100]
- **R²:** [0, 1]
- **K1 (SL ATR çarpanı):** [1.0, 4.0]
- **K2 (TP ATR çarpanı):** [1.0, 6.0]
- **Arka plan aralığı:** 5–300 saniye

### 2.2 Kurumsal rating eşikleri (FAZ 9)
- **AAA:** Skor ≥ 85, R² ≥ 0.78, EV > 0, BOS onayı, volatilite sınırı, pump yok
- **AA:** Skor ≥ 75, R² ≥ 0.65, ADX ≥ 20, 4h bulut üstü, EV > 0
- **A:** Skor ≥ 70, R² ≥ 0.50, EV > 0
- **B:** Skor ≥ 50
- **C:** Diğer
- **PassesFilters:** AA/AAA + EV > 0 + R² ≥ PassesFiltersMinR2 (0.65) + SL/TP > 0 + Z-Score/hacim/çok zaman dilimi geçer

### 2.3 Stop Loss / Take Profit (FAZ 5, 6)
- **K1 (volatilite rejimi):** Bollinger genişliğine göre:
  - BB width < 0.02 → K1 = 1.8 (düşük vol)
  - BB width > 0.10 → K1 = 2.5 (yüksek vol)
  - Diğer → K1 = 2.0 (normal)
- **K2:** Aynı rejime göre 2.0 / 3.0 / 4.0; **k2 ≥ k1 × MinRewardRiskRatio** (2.0) garanti edilir.
- **ClampK1:** K1 ∈ [K1Min=1.8, 4.0]
- **ClampK2:** k2 ∈ [k1×2.0, 6.0]
- **SL:** `entry - k1×ATR`, **TP:** `entry + k2×ATR`

### 2.4 OTE kademe fiyatları (FAZ 7)
- **Kademe 2:** `entryPrice - 0.5×ATR` (geçersizse `entry×0.995`)
- **Kademe 3:** `entryPrice - 1.0×ATR` (geçersizse `entry×0.985`)
- Kademe dolumunda SL/TP: k1=2.0, k2=3.0; ATR yoksa fallback %2.

### 2.5 Risk yönetimi (FAZ 8, 10)
- **İşlem başına risk:** Varsayılan 100 USDT
- **nATR > 5:** Risk = 50 USDT (yüksek volatilite)
- **Günlük zarar limiti:** 500 USDT veya bakiyenin %5’i (aşılırsa yeni otomatik alım yok)
- **IsDailyLossLimitExceeded:** `totalDailyLossUsdt > limitUsdt` veya `totalDailyLossUsdt > balance×(pct/100)`

### 2.6 Trailing Stop (FAZ 5)
- **Aktivasyon:** Girişe göre kâr ≥ %1.5
- **TrailingMultiplier:** `1 - (1.5/100) = 0.985`
- **GetEffectiveTrailingStop:** `newStop = price × 0.985`, **final = max(newStop, initialStopLoss)** (orijinal SL ezilmez)

### 2.7 Pozisyon boyutlama (FAZ 10)
- Max pozisyon: 2000 USDT, max coin tahsis %20, min emir 10 USDT, max emir 5000 USDT
- Kademe oranları: %40 / %30 / %30 (stage1 / stage2 / stage3)

### 2.8 FVG / Order Block (FAZ 4)
- FVG min ATR çarpanı 0.2, min dengesizlik oranı 1.2, max yaş 20 mum
- Order block min güç 0.6; AAA için BOS zorunlu

### 2.9 Giriş kalitesi (FAZ 9)
- **Hacim onayı:** `recentVol/avgVol ≥ 1.2`
- **Çok zaman dilimi:** Score1h, Score4h ≥ 65 ve regression slope > 0
- **Z-Score giriş:** Z-Score < 2.0 (aşırı tepe filtresi)
- **ADX:** AA için ADX(1h,14) ≥ 20

---

## 3. TechnicalIndicators.cs — Teknik Gösterge Formülleri

### 3.1 Trend
- **SMA(period):** Son `period` fiyatın aritmetik ortalaması
- **EMA(period):** α = 2/(period+1), `EMA = (Close - EMA_prev)×α + EMA_prev`
- **MACD:** EMA12 − EMA26; Signal = EMA9(MACD); Histogram = MACD − Signal
- **Bollinger Bands:** Orta = SMA(20), Üst/Alt = Orta ± 2×stdDev(20)
- **ADX(14):** +DM, −DM, TR; Wilder yumuşatma; DX = 100×|+DI−(−DI)|/(+DI+(−DI)); ADX = Wilder(DX)
- **Regression slope (son 10):** En küçük kareler doğrusal regresyon; slope = (n∑xy − ∑x∑y)/(n∑x² − (∑x)²)

### 3.2 Ichimoku
- Tenkan = (9 mum high+low)/2
- Kijun = (26 mum high+low)/2
- Senkou A = (Tenkan+Kijun)/2, Senkou B = (52 mum high+low)/2
- Chikou = son kapanış

### 3.3 Pivot
- P = (H+L+C)/3, R1 = 2P−L, S1 = 2P−H, R2 = P+(H−L), S2 = P−(H−L)

### 3.4 Momentum
- **RSI(14):** RS = ortalama_kazanç/ortalama_kayıp, RSI = 100 − 100/(1+RS)
- **Stochastic:** %K = 100×(Close−Low14)/(High14−Low14), %D ≈ 0.9×%K
- **Stochastic RSI:** RSI serisine Stochastic uygulanır
- **ROC(10):** (Fiyat − Fiyat_10_önce)/Fiyat_10_önce × 100
- **CCI(20):** Typical Price = (H+L+C)/3; CCI = (TP−SMA(TP))/(0.015×MAD(TP))

### 3.5 Volatilite
- **ATR(14):** TR = max(H−L, |H−PC|, |L−PC|); ATR = Wilder(TR)
- **nATR:** (ATR/CurrentPrice)×100
- **Z-Score (klasik):** Son 20 gözlem; (x−μ)/σ
- **Robust Z-Score:** Medyan ve MAD: `0.6745×(x−median)/MAD`
- **R² (son 10):** Doğrusal regresyon; R² = 1 − SS_res/SS_tot

### 3.6 İstatistik / risk
- **Durbin-Watson:** Artıkların ardışık farklarının kareleri toplamı / artıkların kareleri toplamı (2’ye yakın ideal)
- **Kelly:** f = (b×p − q)/b, b = win/loss oranı, p = kazanç olasılığı, q = 1−p
- **Optimal f:** Kelly × 0.25 (kısıtlı fraksiyon)

### 3.7 Yapı ve formasyon
- **DetectSMC:** Son 20 mumda swing high/low; Close > lastHigh → BOS_BULLISH; Close < lastLow → BOS_BEARISH
- **DetectFVG:** 3’lü mum: mum[i].Low > mum[i−2].High → boşluk yukarı (bullish); mum[i].High < mum[i−2].Low → aşağı (bearish)
- **DetectOrderBlock:** Son güçlü hareket mumuna göre destek/direnç seviyesi
- **DetectPatterns:** Hammer, Shooting Star, Doji, Bullish/Bearish Engulfing, Morning Star (gölge/gövde oranları)

---

## 4. CoinAnalyzer.cs — Analiz Akışı ve Hesaplamalar

### 4.1 Veri
- Ticker, 1m/5m/1h/4h klines, order book paralel çekilir
- **Order book dengesizliği:** `(buyDepth−sellDepth)/(buyDepth+sellDepth)`

### 4.2 Gösterge önbelleği (CalculateIndicators)
- **Kalman filtresi:** q=0.0001, r=0.01 ile kapanışlar yumuşatılır
- ATR, nATR, Bollinger genişliği, regression slope, R² (1h yumuşatılmış kapanışlar üzerinden)
- **RVol:** Son 5 mum ortalama hacim / son 20 mum ortalama hacim

### 4.3 Alt skor (CalculateSubScore) — zaman dilimi başına
- Z-Score norm: 1 − |z|/4 (0–1)
- Regresyon: R²×(slope>0 ? 1 : 0.4)
- EMA: Close>EMA20>EMA50 → 1; Close>EMA20 → 0.6; diğer 0.2
- RSI: RSI<30→1, RSI>70→0, arası lineer
- Hacim skoru: recentVol/(avgVol×2) (cap 1)
- Derinlik: (imbalance+1)/2 (0–1)
- Ichimoku: Bulut üstü/yarı/alt
- Formasyon: Bullish→1, Doji→0.5, diğer 0.2
- SMC: BULLISH→1, NONE→0.4, diğer 0
- FVG: Bullish FVG varsa 1, yoksa 0.4  
- **Ağırlıklar:** z 0.15, reg 0.10, ema 0.10, rsi 0.10, vol 0.10, depth 0.10, ichi 0.10, pat 0.10, smc 0.10, fvg 0.05 → toplam skor×100

### 4.4 Çok zaman dilimi skoru (ComputeMultiTimeframeScore)
- Ağırlıklı geometrik ortalama: **s1m^0.15 × s5m^0.20 × s1h^0.30 × s4h^0.35**
- Değerler en az 1 ile sınırlanır (log/negatif skor hatası önlenir)

### 4.5 Rejim (DetectRegime)
- Hacim < 500k → LowLiquidity
- BB width > 0.10 veya ATR/Close > 0.05 → HighVolatility
- R² > 0.6 ve |slope| > 0.0001 → Trend
- Diğer → Range

### 4.6 SL/TP ve risk (ApplySlTpAndRisk)
- k1 = GetK1FromBbWidth(bbWidth), k2 = GetK2FromBbWidth(bbWidth), k2 = ClampK2(k1,k2)
- **SL = CurrentPrice − k1×ATR**, **TP = CurrentPrice + k2×ATR**
- **EV = P(win)×rewardPerUnit − P(lose)×riskPerUnit** (P(win) = Score/100)
- **Kelly = CalculateKelly(P(win), reward/risk)**
- **OptimalF = Kelly×0.25**
- Divergence skoru (RSI/fiyat uyumsuzluğu), Durbin-Watson 1h kapanışları üzerinden

### 4.7 Önerilen miktar (ApplyRecommendedQuantity)
- **riskPerTradeUsdt = GetRiskPerTradeUsdtByNATR(nATR)** (nATR>5 → 50, değilse 100)
- **riskPerUnit = |CurrentPrice − StopLoss|**
- **qtyFromRisk = riskPerTradeUsdt / riskPerUnit**
- **quantity = min(qtyFromRisk, MaxPositionSizeUsdt/CurrentPrice)**, 0 altına düşmez

### 4.8 İcra tipi (ApplyExecutionType)
- Spread% = (bestAsk−bestBid)/ort×100
- **Spread ≤ 0.1% → MARKET**, aksi halde **LIMIT** (OTE Ladder önerilir)

### 4.9 Trailing ve kademe (ApplyTrailingAndLadder)
- BreakEvenStop = CurrentPrice + 0.2×ATR
- TrailingStop = CurrentPrice − 1.5×ATR
- ProfitLadder: CurrentPrice × (1 + i×0.01), i=1..5
- LadderStagePrices: [CurrentPrice×0.995, CurrentPrice×0.985]

### 4.10 Cezalar ve tuzaklar
- **Volatilite cezası:** nATR>8 → 0.25, nATR>5 → 0.10, diğer 0
- **Likidite cezası:** Hacim<1M veya depth<10k → 0.15; hacim<2M → 0.05
- **Pump tuzak:** Büyük mum + (Z>2 veya RVol>2.5)
- **Dump tuzak:** Büyük bearish mum + Z<−2
- **ApplyRegimeAndPenalties:** Pump/Dump −15; −(volPenalty+liqPenalty)×100; LowLiquidity −10; HighVolatility −5

### 4.11 Kurumsal göstergeler (ApplyInstitutionalIndicators)
- Ichimoku 1h/4h: Fiyat > max(SenkouA, SenkouB) → bulut üstü
- ADX(1h, 14), Pivot/S1/R1 (son mumdan)
- DetectedPatterns (TechnicalIndicators.DetectPatterns)

### 4.12 Rating (CalculateRating)
- **AAA:** Skor≥85, R²≥0.78, EV>0, IsAboveCloud, BOS_BULLISH, nATR makul, pump yok
- **AA:** ADX≥20, IsAboveCloud4h, Skor≥75, R²≥0.65, EV>0
- **A / B / C:** Skor ve R² eşikleriyle

### 4.13 Gerekçe ve audit (BuildRationale)
- Rationale metni: Z-Score, R², RVOL, 4h skor, imbalance, rating, bulut, formasyon, BOS, FVG, rejim vb. cümleler
- **PassesFilters:** AA/AAA + EV>0 + R²≥0.65 + SL/TP>0 + ZScoreOk + volumeConfirmed + multiTimeframeOk
- **IsTradeable = PassesFilters**, **RejectReason** aksi durumda neden
- **RiskScore:** (volPenalty+liqPenalty)×100 (0–100)
- **VolatilityScore:** nATR×12.5 (0–100 cap)
- **LiquidityScore:** 100 − liquidityPenalty×200 (0–100)
- **TrendStrengthScore:** ADX (0–100)
- AuditLog: JSON (symbol, score, confidence, penalties, regime, smc, fvg, suggestedSlPct, suggestedTpPct, metrics, evidence, timestamp)

---

## 5. Position.cs — Pozisyon Modeli

- **UnrealizedPnL:** CurrentValue − InvestedAmount
- **UnrealizedPnLPercent:** (UnrealizedPnL/InvestedAmount)×100
- **RiskRewardRatio:** (TakeProfit−Entry)/(Entry−StopLoss), Entry>StopLoss ve TakeProfit>Entry koşuluyla
- **Duration:** UtcNow − OpenedAt
- InitialStopLoss, TrailingStopEnabled, LastPeakPrice, ATRAtOpen, kademe alanları (PlannedEntryPrice2/3, Stage1/2/3Filled, FilledStageXQuantity) FAZ 5–6 ile uyumlu

---

## 6. PositionService.cs — Pozisyon Yaşam Döngüsü

- **OpenPosition:** SL/TP yuvarlama (PriceDecimalPlaces), InitialStopLoss = StopLoss, TrailingActivationPercent, TrailingStepPercent, ATRAtOpen saklanır
- **UpdatePositionPrice:** CurrentPrice güncellenir; UpdateUnrealizedPnL ile CurrentValue, UnrealizedPnL, UnrealizedPnLPercent
- **EvaluateStopLoss:** price ≤ StopLoss → tetiklenir
- **EvaluateTakeProfit:** price ≥ TakeProfit → tetiklenir
- **UpdateTrailingStop (FAZ 5):**  
  - Kâr % = (price−Entry)/Entry×100; aktivasyon eşiği (örn. %1.5) aşılmadan trailing yapılmaz  
  - price > LastPeakPrice ise LastPeakPrice güncellenir  
  - effectiveStop = GetEffectiveTrailingStop(price, InitialStopLoss); effectiveStop > StopLoss ise StopLoss yukarı çekilir (InitialStopLoss ezilmez)
- **GetTotalUnrealizedLossMagnitude:** Açık pozisyonlarda UnrealizedPnL < 0 olanların toplamı (pozitif sayı)

---

## 7. OrderExecutor.cs — Emir Çalıştırma (FAZ 6)

- **Komisyon:** 0.001 (0.1%)
- **TrySimulateOrderFill:** Spread ve likidite kontrolü; fill fiyatı, slippage, komisyon
- **Market alım:** OpenPosition(..., triggerSource); bakiye düşülür
- **Market satım:** Pozisyon bulunur; TradeRecord oluşturulur (EntryPrice, ExitPrice, Commission, CloseReason); RealizedPnL hesaplanır; AddTrade; pozisyon kapatılır veya miktar azaltılır; bakiye artırılır
- Kademeli (ladder) emirler: ATR veya fallback yüzde ile kademe 2/3 fiyatları; dolumda OpenPosition(..., LADDER_FILL, atrAtOpen) ve SL/TP kademe dolumuna göre hesaplanır

---

## 8. TradeHistoryService.cs — Geçmiş ve İstatistik (FAZ 9, 10)

- **AddTrade:** Kayıt atanır; PositionClosed audit event yazılır; RealizedPnL, RealizedPnLPercent, Commission saklanır
- **GetTodayRealizedLossMagnitude:** Bugün (UTC) kapanan işlemlerde RealizedPnL < 0 olanların toplamı (pozitif)
- **HasClosedTradeForSymbolInLastMinutes:** Cooling-off kontrolü (son X dakikada aynı sembolde kapanan var mı)
- **GetStats:**  
  - WinRate = kazanan sayısı/toplam × 100  
  - TotalPnL, TotalProfit, TotalLoss, AveragePnL, BestTrade, WorstTrade  
  - **MaxDrawdown:** Kronolojik kümülatif PnL’de zirveden maksimum düşüş  
  - **CurrentWinStreak / CurrentLossStreak:** En son trade’lerden itibaren  
  - **MaxWinStreak / MaxLossStreak:** Kronolojik geçişte en uzun seri  
  - AverageDuration, TotalCommission

---

## 9. CryptoAIService.cs — Sinyal ve Payload (FAZ 3, 9, 10)

- **BuildOpportunityPayload:** CoinAnalysis → Scanner/UI için tek payload (symbol, currentPrice, change24h, volume24h, score, rationale, stopLoss, takeProfit, breakEven, trailingStop, profitLadder, score1m/5m/1h/4h, adx, zScore, r2, ev, kelly, quantity, execType, nATR, divScore, dw, institutionalRating, detectedPatterns, isAboveCloud, isAboveCloud4h, pivot, s1, r1, passesFilters, regimeType, hasBOS, hasCHoCH, hasFVG, hasOrderBlock, fvgStrength, isTradeable, rejectReason, suggestedEntryType, riskScore, volatilityScore, liquidityScore, trendStrengthScore, rationaleSummary, institutionalRationale, ladderStagePrices, timestamp, bullishTotal, bearishTotal, progress)
- Otomatik alım: PassesFilters, AA/AAA, SL/TP > 0, cooling-off ve max pozisyon kontrolleri; TryAutoBuyAsync içinde risk ve bakiye kontrolü

---

## 10. TradingBackgroundService.cs & TradingBotController.cs (FAZ 7)

- **TradingBackgroundService:** ScanIntervalSeconds’ta tarama; ExecutionIntervalSeconds’ta emir/risk döngüsü; ProcessPendingLadderOrdersAsync, UpdateAllPositionPricesAsync, UpdatePositionsRiskAsync; BackgroundUserId, BackgroundRiskIntervalSec, BackgroundInitialDelaySec
- **TradingBotController:** GetPortfolio (pozisyonlar, istatistikler, son işlemler), ScanMarket (CoinAnalyzer sonuçları); API’den gelen veri Scanner/Portfolio ile aynı sözleşmeyi kullanır

---

## 11. TradingBotOptions.cs & TradingBotOptionsValidator.cs & appsettings.json (FAZ 2, 7, 9, 10)

- Tüm sabitler (K1/K2, risk, limitler, trailing, ladder, skor eşikleri, cooldown, arka plan aralığı vb.) config ile override edilebilir
- Validator: Aralık ve tutarlılık kontrolleri (skor 0–100, R² 0–1, K1 1–4, pozitif oranlar, arka plan aralığı 5–300 sn vb.)

---

## 12. Program.cs (FAZ 2, 7)

- TradingBotOptions ve TradingBotOptionsValidator kaydı
- TradingBackgroundService’in host edilmesi
- SignalR hub’ı ve gerekli servislerin enjeksiyonu

---

## 13. Portfolio.cshtml (FAZ 1)

- Oturum özeti: Toplam PnL, win rate, ortalama süre, maks. çekilme, galibiyet/mağlubiyet serileri
- Pozisyon listesi: Entry, SL, TP, trailing, kademe dolum durumları
- Son işlemler: Entry/Exit, Commission, CloseReason, süre
- Tüm alanlar controller’dan gelen CoinAnalysis/Position/TradeStats/TradeRecord ile doldurulur

---

## 14. CoinAnalysis.cs (FAZ 9, 10)

- Model: Skor, R², EV, Kelly, Z-Score, ADX, nATR, Ichimoku, pivot, BOS/CHoCH/FVG/OB, RiskScore, VolatilityScore, LiquidityScore, TrendStrengthScore, IsTradeable, RejectReason, SuggestedEntryType, LadderStagePrices, RationaleSummary, InstitutionalRationale, EffectiveRiskPerTradeUsdt vb.
- Hesaplamalar CoinAnalyzer ve TechnicalIndicators’ta yapılır; CryptoAIService payload’da camelCase ile UI’a iletilir

---

## 15. Özet Formül Listesi

| Konu | Formül / Kural |
|------|-----------------|
| Skor (alt) | 0.15×zNorm + 0.10×reg + 0.10×ema + 0.10×rsi + 0.10×vol + 0.10×depth + 0.10×ichi + 0.10×pat + 0.10×smc + 0.05×fvg, ×100 |
| Ana skor | s1m^0.15 × s5m^0.20 × s1h^0.30 × s4h^0.35, sonra rejim/ceza düzeltmesi, clamp 0–100 |
| SL | Entry − k1×ATR, k1 ∈ [1.8, 4] |
| TP | Entry + k2×ATR, k2 ≥ k1×2, k2 ∈ [k1×2, 6] |
| Trailing | newStop = price×0.985, StopLoss = max(newStop, InitialStopLoss) |
| Risk tutarı | nATR>5 → 50 USDT, aksi halde 100 USDT |
| Miktar | min(riskUsdt/riskPerUnit, MaxPositionUsdt/price) |
| EV | P(win)×reward − P(lose)×risk |
| Kelly | (b×p−q)/b, b=reward/risk, p=Score/100 |
| Günlük limit | totalDailyLoss > 500 USDT veya totalDailyLoss > balance×5% → alım yok |
| PassesFilters | AA/AAA + EV>0 + R²≥0.65 + SL/TP>0 + ZScore<2 + volumeConfirm + multiTF |

---

*Bu rapor, FAZ 1–10 kapsamındaki algoritma ve matematiksel hesaplamaların tek referans özetidir. Sabit sayılar ve eşikler TradingBotConstants ve appsettings ile güncellenebilir.*
