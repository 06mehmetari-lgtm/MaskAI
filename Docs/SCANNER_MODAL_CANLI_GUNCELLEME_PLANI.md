# Scanner & Grafik Modal — Canlı Güncelleme Planı

Bu plan, **Grafik modalındaki "Sistemden Gelen Teknik Değerler"** alanının ve **Yükselen tarama** (bullish) tablosunun sürekli güncel kalması için yapılacak işleri tanımlar.

---

## 1. Hedefler

| Hedef | Açıklama |
|-------|----------|
| **Modal teknik değerler** | Grafik modalı açıkken, ilgili coin’e ait yeni tarama sonucu geldiğinde veya periyodik yenileme ile "Sistemden Gelen Teknik Değerler" alanı güncellensin. |
| **Yükselen tarama tablosu** | Taranan tüm coin’ler için gelen her yeni/ güncel veri (ReceiveAIOpportunity) anında tabloya yansısın; değişiklik olursa anlık değerler değişsin. |

---

## 2. Mevcut Durum (Kısa)

- **SignalR:** Backend tarama bitince her coin için `ReceiveAIOpportunity` gönderiyor; frontend `addOrUpdateOpportunity(data)` ile `opportunities` dizisini güncelliyor ve `renderTables()` çağırıyor.
- **renderTables:** 200 ms throttle ile tabloyu yeniden çiziyor (immediate=false).
- **Grafik modal:** Açıldığında sadece o anki `opportunities.find(symbol)` ile dolduruluyor; modal açıkken aynı sembole gelen yeni `ReceiveAIOpportunity` ile teknik değerler **güncellenmiyor**.

---

## 3. Yapılacaklar

### 3.1 Grafik modal — "Sistemden Gelen Teknik Değerler" güncellemesi

**Amaç:** Modal açıkken, ilgili sembolün verisi güncellendiğinde teknik değerler alanı da güncellensin.

**Seçenek A — SignalR ile anlık güncelleme (önerilen, backend değişikliği yok)**

- `ReceiveAIOpportunity` handler’ında, veri işlendikten sonra kontrol et:
  - Modal açık mı? (`#chartModal` görünür ve `chartModalSymbol` set mi?)
  - Gelen `data.symbol` === `chartModalSymbol` mı?
- Koşul sağlanıyorsa: **teknik değerler alanını dolduran kod** tek bir fonksiyonda toplanır (örn. `refreshChartModalTechValues(symbol)`). Bu fonksiyon `opportunities.find(o => o.symbol === symbol)` ile güncel item’ı alıp `#chartModalTechValues` içeriğini aynı formatla yeniden render eder.
- Güncelleme sıklığı: Backend’in o sembolü tekrar taradığı anda (tam tarama döngüsüne bağlı, örn. 60 sn).

**Seçenek B — Periyodik yenileme (opsiyonel, daha sık görünüm)**

- Modal açıkken bir timer (örn. 3–5 sn) ile `chartModalSymbol` için `opportunities` içindeki mevcut item’ı okuyup sadece teknik değerler alanını güncelle. Yeni analiz backend’den gelmeden sadece önceden gelen veriyi tekrar göstermiş olur; anlamlı değişim için Seçenek A ile birlikte kullanılabilir.
- İsteğe bağlı: Backend’de "tek sembol hızlı analiz" endpoint’i (örn. `GET /TradingBot/GetSymbolAnalysis?symbol=API3TRY`) ve modal açıkken bu endpoint’e 5–10 sn aralıklarla istek atıp gelen veriyi hem `opportunities` hem modal’da güncellemek. Bu, backend’de ek maliyet ve tasarım gerektirir.

**Öneri:** Önce **Seçenek A** uygulanmalı; modal açıkken aynı sembole gelen her `ReceiveAIOpportunity` ile teknik değerler anında güncellenir. "Mili saniye" beklentisi gerçekçi değildir (analiz saniyeler mertebesinde); güncelleme "her yeni tarama sonucu anında" olur.

**Uygulama adımları (Seçenek A):**

1. `showChartModal` içinde teknik değerlerin doldurulduğu kısım (techPairs listesi + `techEl.innerHTML = ...`) ayrı bir fonksiyona taşınır: `refreshChartModalTechValues(symbol)`. Bu fonksiyon sadece `opportunities` ve DOM kullanır; API çağrısı yapmaz.
2. `showChartModal(symbol)` açılışta bu fonksiyonu çağırır (mevcut davranış korunur).
3. `connection.on("ReceiveAIOpportunity", ...)` içinde, `addOrUpdateOpportunity(data)` sonrasında:
   - `if (chartModalSymbol && data.symbol === chartModalSymbol)` ise `refreshChartModalTechValues(chartModalSymbol)` çağrılır.
4. İstenirse modal açıkken mevcut fiyatı güncellemek için "Mevcut Fiyat" alanı, fiyat WebSocket’ten veya mevcut `item.currentPrice` ile periyodik (örn. 5 sn) tazelenebilir; bu ayrı bir iyileştirme olarak bırakılabilir.

---

### 3.2 Yükselen tarama (ve bearish) — hızlı ve anlık güncelleme

**Amaç:** Tarama sonucu gelen tüm coin’ler için tablo mümkün olduğunca hızlı ve anlık güncellensin.

**Mevcut:** `addOrUpdateOpportunity` zaten her gelen veride `renderTables()` çağırıyor; `renderTables()` 200 ms gecikmeli (throttle) çalışıyor.

**Yapılacaklar:**

1. **Throttle süresini kısaltmak veya güncelleme tipine göre davranmak**
   - Örn. throttle 200 ms yerine 50–100 ms yapılabilir; veya
   - "Güncelleme" (mevcut sembolün verisi) geliyorsa `renderTables(true)` (immediate), "yeni sembol" geliyorsa throttle’lı `renderTables()` kullanılabilir. Böylece değişen coin’lerin satırları anında güncellenir.

2. **Tutarlı anlık güncelleme**
   - Her `ReceiveAIOpportunity` sonrası `renderTables(true)` çağrılırsa tablo her mesajda anında güncellenir. Çok sık mesaj gelirse (çok sayıda coin) performans için tek seferde toplu render tercih edilebilir; bu durumda kısa throttle (50–80 ms) yeterli olur.

3. **Backend tarama sıklığı (opsiyonel)**
   - Daha sık güncelleme için `ScanIntervalSeconds` (appsettings / TradingBotOptions) düşürülebilir (örn. 60 → 45 veya 30). Böylece tüm liste daha sık taranır ve SignalR ile daha sık veri gelir; tablo ve modal güncellemeleri de buna göre sıklaşır.

**Öneri:**  
- `addOrUpdateOpportunity` içinde `renderTables(true)` kullanmak (veya throttle’ı 50–80 ms yapmak).  
- Gerekirse backend’de `ScanIntervalSeconds` değeri dokümente edilip isteğe bağlı düşürülebilir.

---

## 4. Teknik Özet

| Bileşen | Değişiklik | Dosya |
|--------|------------|--------|
| Modal teknik değerler | `refreshChartModalTechValues(symbol)` fonksiyonu; ReceiveAIOpportunity’de modal açıksa ve sembol eşleşiyorsa çağrı | Scanner.cshtml |
| Yükselen/Bearish tablo | renderTables(true) veya kısa throttle (50–80 ms) ile anlık/ hızlı güncelleme | Scanner.cshtml |
| (Opsiyonel) Backend | ScanIntervalSeconds düşürme veya tek-sembol analiz endpoint’i | appsettings, TradingBotController |

---

## 5. Örnek Akış (Plan sonrası)

1. Kullanıcı API3TRY için grafik modalını açar → "Sistemden Gelen Teknik Değerler" o anki `opportunities` verisiyle doldurulur.
2. Backend bir süre sonra API3TRY’yi tekrar tarar ve `ReceiveAIOpportunity` ile yeni veriyi gönderir.
3. Frontend `addOrUpdateOpportunity(data)` ile `opportunities` içindeki API3TRY kaydını günceller.
4. `data.symbol === 'API3TRY'` ve `chartModalSymbol === 'API3TRY'` olduğu için `refreshChartModalTechValues('API3TRY')` çağrılır → modal içindeki teknik değerler alanı, yeni skor, R², EV, SL/TP vb. ile anında güncellenir.
5. Aynı anda `renderTables(true)` (veya kısa throttle) ile yükselen tarama tablosunda API3TRY satırı da güncel değerlerle yenilenir.

---

## 6. Dikkat Edilecekler

- **Mili saniye:** Gerçek analiz saniyeler sürdüğü için "mili saniyede bir tam tarama" mümkün değildir. Anlamlı olan: "yeni tarama sonucu gelir gelmez" (SignalR ile) veya "birkaç saniyede bir" (periyodik veya tek-sembol endpoint) güncelleme.
- **Performans:** Çok sayıda coin aynı anda gelirse, her biri için `renderTables(true)` DOM’u sık günceller. Throttle 50–80 ms ile sınırlamak veya sadece "güncelleme" mesajlarında immediate kullanmak makul bir denge sağlar.
- **Modal kapatma:** Modal kapatıldığında `chartModalSymbol = null` yapılmaya devam etmeli; böylece kapalıyken gereksiz güncelleme çağrılmaz.

---

*Bu plan, Scanner.cshtml (SignalR handler, showChartModal, addOrUpdateOpportunity, renderTables) ve isteğe bağlı backend ayarları ile uyumludur.*
