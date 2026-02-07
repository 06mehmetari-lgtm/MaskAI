# Faz 1 – Faz 10 Kod Değişiklik Raporu

**Kaynak:** `TRADINGBOT_UYGULAMA_PLANI.md`, `TRADINGBOT_SCANNER_PORTFOLIO_ANALIZ_RAPORU.md`  
**Tarih:** 2026-02-07  
**Kapsam:** TradingBot uygulama planındaki Faz 1–10 için değişen sayfalar ve dosyaların özeti.

---

## Özet Tablo

| Faz | Konu | Değişen dosyalar (ana) |
|-----|------|------------------------|
| 1 | Win Rate + Portfolio metrik açıklamaları | Portfolio.cshtml |
| 2 | Sabitler / konfigürasyon (tek kaynak) | TradingBotConstants.cs, TradingBotOptions.cs, appsettings.json, Program.cs |
| 3 | AA/AAA + PassesFilters + IsAboveCloud + Rating | CoinAnalyzer.cs, CryptoAIService.cs |
| 4 | Whale/Sentiment 0; SL/TP; RecommendedQuantity | CoinAnalyzer.cs, TradingBotConstants.cs |
| 5 | InitialStopLoss + trailing mantığı | Position.cs, PositionService.cs, TradingBotConstants.cs |
| 6 | Kademe ATR + kademe dolumunda SL/TP | OrderExecutor.cs, Position.cs, TradingBotConstants.cs |
| 7 | Arka plan görevi (ladder + risk periyodik) | TradingBackgroundService.cs, Program.cs, TradingBotController.cs, TradingBotOptions |
| 8 | Portfolio: Manuel/Bot sekmesi | Portfolio.cshtml, (API gerekirse TradingBotController) |
| 9 | Kar odaklı: parametreler, ADX, cooling-off, max pozisyon | TradingBotConstants, CoinAnalysis, TradeHistoryService, CoinAnalyzer, CryptoAIService, TechnicalIndicators, TradingBotOptions, Validator |
| 10 | Kar odaklı: günlük zarar, nATR risk | TradingBotConstants, TradeHistoryService, CoinAnalyzer, CryptoAIService, PositionService, CoinAnalysis, Options, appsettings |

---

## FAZ 1 — Win Rate ve Portfolio Metrik Açıklamaları

**Rapor:** B.5, C.10, §5.1, §5.2

### Değişen dosya

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAl_UI/Views/TradingBot/Portfolio.cshtml` | Win Rate gösterimi düzeltildi (backend 0–100 gönderiyor, frontend’de ek *100 kaldırıldı). "Toplam Kar/Zarar" ve "Net getiri" alanlarına açıklama metinleri eklendi (açık pozisyonlar vs kapanan işlemler). |

### Özet

- Win Rate artık 0–100 aralığında doğru gösteriliyor (2886% hatası giderildi).
- "Toplam K/Z" = açık pozisyonlar (henüz satılmadı); "Net getiri" = sadece kapanan işlemler (gerçekleşen kâr/zarar) metinleri eklendi.

---

## FAZ 2 — Sabitler ve Konfigürasyon (Tek Kaynak)

**Rapor:** B.1

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | Tüm algoritma sabitleri (skor, R², K1/K2, risk, kademe, trailing, aralık vb.) tek sınıfta toplandı. |
| `MaskAl_UI/Options/TradingBotOptions.cs` | appsettings "TradingBot" bölümünden okunan seçenekler (IOptions pattern). |
| `MaskAl_UI/Options/TradingBotOptionsValidator.cs` | Başlangıçta options doğrulama (Faz 2 üst seviye). |
| `MaskAl_UI/appsettings.json` | "TradingBot" bölümü (MinScoreAAA, K1Min, RiskPerTradeUsdt, BackgroundRiskIntervalSec vb.). |
| `MaskAl_UI/Program.cs` | TradingBot options ve validator kayıtları; arka plan servisi (Faz 7) kaydı. |

### Özet

- Magic number’lar kaldırıldı; sabitler `TradingBotConstants` ve isteğe bağlı config ile tek kaynaktan geliyor.

---

## FAZ 3 — Otomatik Alım Sadece AA/AAA, PassesFilters, IsAboveCloud, Rating

**Rapor:** B.2, C.1–C.3, §2.1–2.3

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/Analysis/CoinAnalyzer.cs` | IsAboveCloud 1h Ichimoku ile set ediliyor. CalculateRating: AAA/AA/A için EV, R², IsAboveCloud (AAA) kriterleri. PassesFilters = (AA veya AAA) ve EV>0 ve R²≥MinR2Aa. |
| `MaskAl_UI/Services/CryptoAIService.cs` | Otomatik alım yalnızca AA ve AAA reytingi ile; PassesFilters ve SL/TP > 0 kontrolü. |

### Özet

- A reytingi ile otomatik alım kaldırıldı. Sadece AA/AAA + PassesFilters + geçerli SL/TP ile alım yapılıyor.

---

## FAZ 4 — Whale/Sentiment 0; SL/TP Formülleri; RecommendedQuantity Tavanı

**Rapor:** B.2, C.4, C.5, §2.4–2.5

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/Analysis/CoinAnalyzer.cs` | WhaleTransfers/SentimentScore skor ve alım kararında kullanılmıyor (0/placeholder). SL/TP: k1≥K1Min (1.8), k2/k1≥MinRewardRiskRatio. RecommendedQuantity = min(cashToRisk/riskPerUnit, MaxPositionSizeUsdt/CurrentPrice). |
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | K1/K2, MinRewardRiskRatio, RiskPerTradeUsdt, MaxPositionSizeUsdt; GetK1FromBbWidth, GetK2FromBbWidth, ClampK1, ClampK2. |

### Özet

- Dar stop önlendi (k1 min 1.8); TP/SL oranı ve miktar tavanı sabitlerle tek kaynakta.

---

## FAZ 5 — Position.InitialStopLoss ve Trailing Mantığı

**Rapor:** B.4, C.9, §4.1

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/Models/Position.cs` | InitialStopLoss property eklendi; açılışta/kademe dolumunda StopLoss ile aynı atanıyor. |
| `MaskAL.Domain.TradingBot/Services/PositionService.cs` | OpenPosition’da InitialStopLoss = sl. UpdatePositionsRiskAsync: trailing sadece kâr eşiğinden sonra; StopLoss = Max(newStop, InitialStopLoss). TryApplyTrailingStop. |
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | TrailingActivationPercent, TrailingPercentBelowPeak, GetEffectiveTrailingStop. |

### Özet

- Trailing stop orijinal SL’i ezmiyor; sadece kâr eşiğinden sonra devreye giriyor ve InitialStopLoss’un altına inmiyor.

---

## FAZ 6 — Kademe ATR Bazlı; Kademe Dolumunda SL/TP

**Rapor:** B.3, C.6, C.8, §3.1, §3.3

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/Services/OrderExecutor.cs` | Kademe 2/3 limit fiyatları ATR bazlı (giriş - 0.5*ATR, -1.0*ATR); fallback yüzde. ProcessPendingLadderOrdersAsync: dolumda ortalama giriş + SL/TP güncellemesi; yeni pozisyon asla SL/TP 0/0 ile açılmıyor. |
| `MaskAL.Domain.TradingBot/Models/Position.cs` | ATRAtOpen property (kademe dolumunda SL/TP hesabı için). |
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | Ladder ATR çarpanları, ATR fallback oranı. |

### Özet

- Kademe limitleri volatiliteye uyumlu (ATR); kademe dolumunda ortalama giriş ve SL/TP güncelleniyor; yeni pozisyon her zaman SL/TP > 0 ile açılıyor.

---

## FAZ 7 — Arka Plan Görevi (Ladder + Risk Periyodik)

**Rapor:** B.3, C.7, §3.2, §4.2

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAl_UI/Services/TradingBackgroundService.cs` | Periyodik timer: ProcessPendingLadderOrdersAsync, UpdateAllPositionPricesAsync, UpdatePositionsRiskAsync (SL/TP/trailing tetiklenince satış). GetPortfolio açık olmasa da çalışır. |
| `MaskAl_UI/Program.cs` | TradingBackgroundService host olarak eklenir. |
| `MaskAl_UI/Controllers/TradingBotController.cs` | GetPortfolio: fiyat güncelleme + risk & ladder (Faz 7 ile aynı 3 adım; anlık güncel veri için). |
| `MaskAl_UI/Options/TradingBotOptions.cs` | BackgroundRiskIntervalSec, BackgroundUserId, BackgroundInitialDelaySec. |
| `MaskAl_UI/Options/TradingBotOptionsValidator.cs` | Arka plan aralığı ve kullanıcı doğrulaması. |

### Özet

- Kademe dolumu ve SL/TP/trailing kontrolü sayfa açık olmasa bile periyodik arka plan görevi ile çalışıyor.

---

## FAZ 8 — Portfolio: Manuel/Bot Sekmesi

**Rapor:** B.5, §5.3

### Değişen dosya

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAl_UI/Views/TradingBot/Portfolio.cshtml` | Tetikleyici kaynak sabitleri (BOT_DISCOVERED vs diğerleri). "Manuel / Bot" sekmesi veya filtre: Scanner dışı = triggerSource !== 'BOT_DISCOVERED'. Klavye erişilebilirliği (sekme odağı). |

### Özet

- Kullanıcı pozisyonları tetikleyici kaynağa göre (Manuel / Bot) filtreleyebiliyor.

---

## FAZ 9 — Kar Odaklı: Parametreler, Giriş Kalitesi, ADX, Cooling-off, Max Pozisyon

**Rapor:** Bölüm F (F.1, F.4, F.6, F.7)

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | MaxOpenPositions, CoolingOffMinutes, ScoreMultiTimeframeMin, VolumeConfirmRatio, ZScoreMaxForEntry, ADXMinForAa, ADXMinForAaFloor; MinR2/MinRewardRiskRatio/Trailing eşikleri; PassesVolumeConfirm, PassesMultiTimeframeScore, PassesZScoreForEntry. |
| `MaskAL.Domain.TradingBot/Models/CoinAnalysis.cs` | IsAboveCloud4h (4h Ichimoku; AA kriteri). |
| `MaskAL.Domain.TradingBot/Services/TradeHistoryService.cs` | HasClosedTradeForSymbolInLastMinutes (cooling-off). |
| `MaskAL.Domain.TradingBot/Analysis/CoinAnalyzer.cs` | ADX(1h), 4h Ichimoku IsAboveCloud4h. CalculateRating: AA için ADX≥20 ve IsAboveCloud4h; ADX<15 ise sadece AAA. GenerateRationale: hacim onayı (5/20 mum), çok zaman dilimi, ZScore; PassesFilters buna göre; AuditLog’a adx, isAboveCloud4h, volumeConfirmed, multiTimeframeOk, zScoreOk. |
| `MaskAL.Domain.TradingBot/Analysis/TechnicalIndicators.cs` | CalculateADX: Wilder smoothing ile tam ADX. |
| `MaskAl_UI/Services/CryptoAIService.cs` | Otomatik alım öncesi: cooling-off (HasClosedTradeForSymbolInLastMinutes), max açık pozisyon (GetOpenPositions.Count >= MaxOpenPositions); BackgroundUserId config’ten. |
| `MaskAl_UI/Options/TradingBotOptions.cs` | FAZ 9 alanları (MaxOpenPositions, CoolingOffMinutes, ScoreMultiTimeframeMin, VolumeConfirmRatio, ZScoreMaxForEntry, ADXMinForAa). |
| `MaskAl_UI/Options/TradingBotOptionsValidator.cs` | FAZ 9 validasyonları. |

### Özet

- Giriş kalitesi: hacim onayı, çok zaman dilimi skoru, ZScore filtresi. AA için ADX ve 4h bulut üstü; cooling-off ve max açık pozisyon ile yeni alım kısıtlanıyor.

---

## FAZ 10 — Kar Odaklı: Günlük Zarar Limiti, nATR Risk (Partial TP Opsiyonel)

**Rapor:** F.2, F.3

### Değişen dosyalar

| Dosya | Değişiklik özeti |
|-------|------------------|
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | DailyLossLimitUsdt, DailyLossLimitPercentOfBalance, nATRThresholdForReducedRisk, RiskPerTradeHighVolatilityUsdt; GetRiskPerTradeUsdtByNATR(nATR); IsDailyLossLimitExceeded (config override’lı overload). |
| `MaskAL.Domain.TradingBot/Services/TradeHistoryService.cs` | GetTodayRealizedLossMagnitude(userId) — bugün (UTC) kapanan zarar eden işlemlerin toplam büyüklüğü. |
| `MaskAL.Domain.TradingBot/Analysis/CoinAnalyzer.cs` | RecommendedQuantity: cashToRisk = GetRiskPerTradeUsdtByNATR(analysis.nATR) (nATR>5 → 50 USDT, aksi halde 100). EffectiveRiskPerTradeUsdt set; AuditLog’a riskPerTradeUsdt, nATR. |
| `MaskAL.Domain.TradingBot/Models/CoinAnalysis.cs` | EffectiveRiskPerTradeUsdt property. |
| `MaskAL.Domain.TradingBot/Services/PositionService.cs` | GetTotalUnrealizedLossMagnitude(userId) — açık pozisyonlardaki unrealized zarar büyüklüğü. |
| `MaskAl_UI/Services/CryptoAIService.cs` | Otomatik alım öncesi: UpdateAllPositionPricesAsync; todayRealizedLoss + unrealizedLossMagnitude; config’ten limit override; IsDailyLossLimitExceeded ile kontrol; WalletService; ayrıntılı debug log. |
| `MaskAl_UI/Options/TradingBotOptions.cs` | DailyLossLimitUsdt, DailyLossLimitPercentOfBalance, nATRThresholdForReducedRisk, RiskPerTradeHighVolatilityUsdt. |
| `MaskAl_UI/Options/TradingBotOptionsValidator.cs` | FAZ 10 alanları validasyonu. |
| `MaskAl_UI/appsettings.json` | TradingBot: DailyLossLimitUsdt, DailyLossLimitPercentOfBalance, nATRThresholdForReducedRisk, RiskPerTradeHighVolatilityUsdt. |

### Özet

- Günlük zarar limiti: bugünkü realized + açık pozisyonlardaki unrealized zarar > 500 USDT veya bakiyenin %5’i ise yeni otomatik alım yok (config ile override edilebilir). nATR > 5 ise işlem başına risk 50 USDT, aksi halde 100 USDT. Partial TP planda ileride eklenmek üzere bırakıldı.

---

## Dosya Bazlı Özet (Tüm Fazlar)

| Dosya | İlgili fazlar |
|-------|----------------|
| `MaskAl_UI/Views/TradingBot/Portfolio.cshtml` | 1, 8 |
| `MaskAL.Domain.TradingBot/TradingBotConstants.cs` | 2, 4, 5, 6, 9, 10 |
| `MaskAl_UI/Options/TradingBotOptions.cs` | 2, 7, 9, 10 |
| `MaskAl_UI/Options/TradingBotOptionsValidator.cs` | 2, 7, 9, 10 |
| `MaskAl_UI/appsettings.json` | 2, 10 |
| `MaskAl_UI/Program.cs` | 2, 7 |
| `MaskAL.Domain.TradingBot/Analysis/CoinAnalyzer.cs` | 3, 4, 9, 10 |
| `MaskAl_UI/Services/CryptoAIService.cs` | 3, 9, 10 |
| `MaskAL.Domain.TradingBot/Models/Position.cs` | 5, 6 |
| `MaskAL.Domain.TradingBot/Services/PositionService.cs` | 5, 10 |
| `MaskAL.Domain.TradingBot/Services/OrderExecutor.cs` | 6 |
| `MaskAl_UI/Services/TradingBackgroundService.cs` | 7 |
| `MaskAl_UI/Controllers/TradingBotController.cs` | 7 |
| `MaskAL.Domain.TradingBot/Models/CoinAnalysis.cs` | 9, 10 |
| `MaskAL.Domain.TradingBot/Services/TradeHistoryService.cs` | 9, 10 |
| `MaskAL.Domain.TradingBot/Analysis/TechnicalIndicators.cs` | 9 |

---

*Bu rapor, `TRADINGBOT_UYGULAMA_PLANI.md` ve `TRADINGBOT_SCANNER_PORTFOLIO_ANALIZ_RAPORU.md` referans alınarak hazırlanmıştır.*
