# Portfolio — En Yüksek Kazanç, Eksiklikler, Daha Çok Al-Sat, Kesin Kazanma (İnce Ayrıntı)

**Tarih:** 2026-02-07  
**İlişkili plan:** [PORTFOLIO_ZARAR_ETMEME_VE_DERINLIK_PLANI.md](PORTFOLIO_ZARAR_ETMEME_VE_DERINLIK_PLANI.md) (Bölüm 1–4).  
**Amaç:** En yüksek kazancı nasıl hedefleriz, projede kalan eksikler nelerdir, daha çok al-sat için ne gerekir, kesin kazanma ihtimali nasıl artar ve **Portfolio sayfasının en ince ayrıntısı** (hangi veri nereden geliyor).

---

## 1. PORTFOLIO SAYFASI — SATIR SATIR VERİ VE EKSİKLER

| Bölüm / HTML id | Veri kaynağı | Açıklama | Eksik / not |
|------------------|--------------|----------|-------------|
| **valTotal** | wallet.totalValue | Net portföy değeri | — |
| **valBalance** | wallet.currentBalance | Kullanılabilir bakiye | — |
| **valLocked** | wallet.lockedBalance | Rezerve | — |
| **valTamBakiye** | currentBalance + lockedBalance | Tam bakiye | — |
| **valPnL, valPnLPercent** | positions (unrealized toplam) | Açık pozisyonlar K/Z | Açıklama metni var. |
| **valWinRate** | stats.winRate | 0–100; frontend çift çarpma yok | — |
| **lblTotalTrades** | stats.totalTrades | Kapanan işlem sayısı | — |
| **sessionSummaryCard** | wallet + stats | Başlangıç, şu an değer, toplam kâr/zarar, net getiri, ort. süre, max drawdown, seriler | — |
| **riskSummaryCard** | riskSummary | Açık pozisyon sayısı, yeni alım açılabilir mi, bugünkü zarar, unrealized zarar, kalan bütçe, günlük/drawdown limit aşıldı mı | Uygulandı. |
| **positionsTable** | positions | Her pozisyon: symbol, triggerSource, quantity, entry, current, K/Z, süre, rationale, detay butonu | — |
| **pendingOrdersList** | orders (PENDING, ladder) | Bekleyen kademe emirleri | — |
| **recentTradesBody** | recentTrades + orders (FILLED) → buildRecentActivity | Alındı/Satıldı listesi | — |
| **liveMarketBody** | positions | Anlık fiyat, değer, K/Z % | — |
| **livePositionsSummary** | positions | Elimdeki coinler özet | — |
| **Kuantum Veri Hattı** | SignalR ReceivePortfolioScanProgress | Tarama ilerlemesi, son taramada SL/TP ve kademe değişiklikleri | — |
| **scanDetailModal** | window.lastPortfolioScanChanges | Tarama sonrası hangi sembolde ne değişti | — |
| **tradeModal** | positions (seçilen symbol) | Giriş, TP, SL, trailing, kademeler, Trade Memory (orijinal SL, TP1, rating, BOS/CHoCH/FVG, trend, TP1 kısmi %) | Snapshot yoksa Trade Memory gizlenir. |
| **pendingOrderModal** | orders (PENDING) | Bekleyen emir detayı | — |
| **nearMissTable** | SignalR ReceiveAIOpportunity (skor 40–50) | Ramak kala sinyaller | — |

**Sayfa zamanlama:**

- GetPortfolio: 2s (skipPriceUpdate=true), 15s (full update).
- StartPortfolioScan: sayfa açılışında 1s sonra + her 60s; ReceiveBotBuy gelince loadPortfolio(true) + startPortfolioScan.

**Eksik UI (ince ayrıntı):**

- Pozisyon satırında veya modal’da **anlık derinlik** (spread bps, order book pressure) yok; isteğe CoinData/Api/OrderBook ile çekilip gösterilebilir.
- Pozisyon tablosunda **EV, R², rating** kolonu yok (modal’da var); isteğe kolon eklenebilir.
- riskSummary’de **“kalan bütçe ile tahmini max işlem sayısı”** (remainingBudgetUsdt / riskPerTrade) tek cümle ile gösterilebilir.

---

## 2. EN YÜKSEK KAZANÇ — MATEMATİK VE TAKTİK

**Hedef:** Zarar etmeme ve drawdown kısıtları altında **beklenen değeri** maksimize etmek.

**Formül (işlem başı):**  
\( \text{EV} = p \cdot (\text{TP} - \text{Entry}) - (1-p) \cdot (\text{Entry} - \text{SL}) \).  
Kazanç için EV > 0; **TP/SL oranı (R:R)** yüksek ve **p** (kazanma olasılığı) skor/rating ile tutarlı olmalı.

**En yüksek kazanç lehine yapılabilecekler:**

1. **Sadece yüksek EV + AA/AAA giriş** — Zaten var (PassesFilters, IsAutoBuyRating).
2. **TP/SL oranı** — k2/k1 ≥ MinRewardRiskRatio (1.5–2); config ile 2.0’a çekilebilir.
3. **Kârı kilitlemek (TP1 kısmi satış):** Fiyat **InitialTakeProfitPrice (TP1)**’e gelince pozisyonun **PartialSellAtTP1Percent** (örn. %30) kadarını sat; kalanı TP2/TP3 veya trailing’e bırak. Hem kâr garanti altına alınır hem “winners run” devam eder.
4. **Trailing ile kârı büyütmek** — Trailing sadece kâr eşiğinden sonra, InitialStopLoss’un altına inmeden.
5. **Kelly / OptimalF** — Pozisyon büyüklüğü risk bazlı; isteğe Kelly fraksiyonu ile üst sınır.

**Projede eksik (kazanç odaklı):**

- **TP1’de kısmi satış uygulanmıyor.** `EvaluateTakeProfit` tüm pozisyonu kapatıyor; TP1’e gelince kısmi satış (partial close) + kalan miktarda TP2/trailing mantığı yok. Bu eklenirse hem kâr kilidi hem “let winners run” birlikte sağlanır.

---

## 3. PROJEDE KALAN EKSİKLİKLER (ÖZET TABLO)

| # | Eksik | Etki | Öncelik |
|---|--------|------|---------|
| 1 | **TP1’de kısmi satış (partial close)** | Kâr kilidi + kalan pozisyonla yukarı koşu | Yüksek |
| 2 | **Kademe dolumunda SL/TP güncellemesi** | Kademe 2/3 dolunca ortalama girişe göre SL/TP yeniden set | Orta |
| 3 | **Modal’da anlık derinlik (spread/pressure)** | Giriş/çıkış kalitesi bilgisi | Düşük |
| 4 | **WhaleTransfers / SentimentScore** | Placeholder ise skor güvenilmez; 0 veya nötr yapılmalı | Orta |
| 5 | **Pozisyon tablosunda EV veya rating kolonu** | Hızlı kalite okuma | Düşük |
| 6 | **riskSummary’de “tahmini kalan işlem sayısı”** | remainingBudgetUsdt / riskPerTrade ile tek satır | Düşük |

*(Bölüm 1–4’teki Trade Memory, riskSummary, arka plan job, derinlik metrikleri, dump pressure uygulandığı varsayılmaktadır.)*

---

## 4. NE OLSA DAHA ÇOK AL-SAT YAPAR? (GÜVENLİ ARTIŞ)

“Daha çok al-sat” = fırsat ve gerçekleşen işlem sayısı artar; **zarar etmeme** ve **kalite** bozulmamalı.

| Yapılacak | Etki | Risk |
|-----------|------|------|
| **Scanner aralığını kısaltmak** (örn. 60s → 45s) | Aynı gün daha fazla coin taranır, AA/AAA sinyali daha sık gelir | API limit, sunucu yükü |
| **Max açık pozisyon (N_max)** makul artış (örn. 20 → 25) | Aynı anda daha fazla pozisyon; daha fazla işlem | Sermaye dağılır, drawdown artar |
| **Cooldown süresini kısaltmak** (örn. 60 dk → 45 dk) | Aynı sembole daha erken tekrar giriş | Ardışık kayıp riski |
| **Günlük zarar limitini** (L_day) çok gevşetmemek | Bütçe aşılmaz, yeni alım devam eder | Limit çok yüksekse bir günde büyük zarar |
| **Sadece AA/AAA + PassesFilters** | Kaliteli sinyal = daha çok **kazançlı** işlem; **A ile otomatik alım yapılmamalı** (zayıf sinyalle sık alım zarar artırır) | — |
| **Kademe dolumunun arka planda sık çalışması** | Limit emirler daha çabuk “dolmuş” sayılır | TradingBackgroundService zaten periyodik |

**Özet:** Daha çok al-sat için tarama sıklığı, N_max ve cooldown **makul** şekilde artırılabilir; sinyal kalitesi (AA/AAA) ve günlük/drawdown limiti **sert** kalmalı.

---

## 5. KESİN KAZANMA İHTİMALİNİ ARTIRAN FAKTÖRLER

“Kesin kazanma” = win rate ve beklenen değer artar; kayıplar sınırlı tutulur.

| Faktör | Nasıl artırılır |
|--------|-------------------|
| **Giriş kalitesi** | Sadece AA/AAA, PassesFilters (EV>0, R²≥0,65, SL/TP>0, Z-Score, hacim, çok zaman dilimi). A reytingi otomatik alıma **alınmaz**. |
| **IsAboveCloud / IsAboveCloud4h** | CoinAnalyzer’da set (mevcut); AAA/AA için zorunlu. |
| **Stop’un anlamlı olması** | k1 min 1.8, ATR bazlı; trailing **InitialStopLoss**’un altına inmez. |
| **TP/SL oranı** | MinRewardRiskRatio ≥ 1.5–2; k2/k1 bu oranın altına düşmez. |
| **Dump’tan kaçış** | DetectDumpCondition (skor, rating, RSI, fiyat, order book pressure); EMERGENCY_DUMP ile tam kapanış. |
| **Trade Memory** | İlk SL/TP “akılda kalır”; sonraki taramada TP/SL aşağı çekilmez, sadece trailing ile yukarı gider. |
| **Günlük / drawdown limiti** | Kötü günde yeni alım kesilir; mevcut pozisyonlar yönetilmeye devam (SL/TP, dump). |
| **Kısmi satış TP1** | TP1’de kâr kilidi (örn. %30 sat); kalanla devam = hem kâr garantisi hem yukarı potansiyel. |

**Matematik:** Win rate = kazançlı işlem / toplam kapanan işlem. Bunu artırmak için: **yanlış girişleri** azalt (sadece AA/AAA, EV>0, güçlü R²), **doğru çıkışları** artır (SL ile kesin kes, TP1 kısmi + trailing ile kârı büyüt). “Kesin kazanma” %100 değil; **EV > 0** ve **risk kontrollü** sistemle uzun vadede pozitif beklenen değer hedeflenir.

---

## 6. AKIŞ ÖZETİ (GÜNCEL)

```
[SCANNER] → AA/AAA + PassesFilters → TryAutoBuyAsync
    → Günlük limit / drawdown / remainingBudget / N_max / cooldown / bakiye
    → ExecuteLadderedOrderAsync → Trade Memory snapshot
[PORTFOLIO SAYFA]
  GetPortfolio (2s/15s) → wallet, positions (Trade Memory + initialStopLoss), orders, recentTrades, stats, riskSummary
  StartPortfolioScan → açık + bekleyen semboller → ScanSymbolsAsync
    → Dump? (skor, RSI, pressure) → EMERGENCY_DUMP
    → Snapshot backfill; ApplySLTPRespectingMemory; ApplyAnalysisToPendingOrders
[ARKA PLAN] TradingBackgroundService → periyodik ProcessPendingLadderOrdersAsync + UpdatePositionsRiskAsync
[EKSİK] TP1 kısmi satış (partial close) → uygulanırsa kâr kilidi + let winners run
```

---

## 7. SONUÇ

- **En yüksek kazanç:** EV > 0 giriş, yüksek R:R, **TP1 kısmi satış** (uygulanmalı), trailing ile kârı büyütmek, Kelly/risk ile boyutlama.
- **Projede eksik:** TP1’de kısmi satış, (isteğe) modal derinlik, kademe dolumunda SL/TP, Whale/Sentiment nötr, riskSummary’de “tahmini kalan işlem sayısı”.
- **Daha çok al-sat:** Tarama sıklığı, N_max, cooldown makul artırılabilir; sinyal kalitesi (AA/AAA) ve günlük/drawdown limiti **korunmalı**.
- **Kesin kazanma ihtimali:** Girişte sadece AA/AAA + PassesFilters, anlamlı SL/TP, Trade Memory, dump koruması, TP1 kısmi satış ile kâr kilidi ve “let winners run” birlikte hedeflenir.
- **Portfolio sayfası:** Veri kaynakları ve bölümler yukarıdaki tabloda en ince ayrıntısıyla listelenmiştir; eksik UI isteğe bağlı geliştirmelerle tamamlanabilir.
