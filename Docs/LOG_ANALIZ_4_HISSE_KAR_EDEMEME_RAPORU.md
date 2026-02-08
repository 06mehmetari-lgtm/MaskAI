# Log Analizi: 4 Farklı Hisse – 10 Saatlik Al/Sat Raporu
## Neden Kar Edemedik, Hatalar ve Aksiyon Planı

**Tarih:** 2026-02-07 / 2026-02-08  
**Kaynak:** LOG RAPOR 4 FARKLI HİSSE 10 SAATLİK VERİ ALA SAT RAPORU.txt  
**Semboller:** BONKUSDT, ETCUSDT, ICPTRY (+ bir sembol daha logda)

---

## 1. Özet Bulgular

| Bulgu | Açıklama |
|-------|----------|
| **Tüm kapanışlar EMERGENCY_DUMP** | Hiçbir pozisyon **Stop Loss (SL)** veya **Take Profit (TP)** ile kapanmamış; hepsi **EMERGENCY_DUMP** (acil çıkış) ile kapanmış. |
| **Kar edilen işlem yok** | Logda sadece zarar kayıtları var: ETCUSDT -10.08 / -3.52 USDT, ICPTRY -8.35 / -23.83 / -5.18 USDT. |
| **Çok kısa tutma süreleri** | 17 dk, 26 dk, 37 dk, 1.3 saat, 1.6 saat – pozisyonlar TP’ye veya SL’ye varmadan erken kapatılmış. |
| **Al/Sat “ayarlı” değil** | SL/TP seviyeleri atanıyor ve Trade Memory ile korunuyor; ancak **Portfolio taraması** sırasında **dump koşulu** tetiklenince pozisyon doğrudan satılıyor. Yani al/sat “ayarı” SL/TP değil, **dump koşulu** tarafından baskılanıyor. |

---

## 2. Neden Kar Edemiyoruz?

### 2.1 EMERGENCY_DUMP çok erken tetikleniyor

Portfolio taraması her döngüde açık pozisyonları tarıyor. **DetectDumpCondition** aşağıdaki durumlarda **true** dönüyor ve pozisyon **anında** piyasa emri ile satılıyor:

1. **Skor çöküşü:** Canlı analizde **Score < 45** veya **Rating = "C"** **ve** (fiyat girişin altında **veya** girişten %3+ düşüş)  
   → Normal bir geri çekilmede skor geçici düşebilir; pozisyon henüz SL’e gelmeden kapanıyor.

2. **RSI aşırı satım:** **RSI < 28** **ve** fiyat girişin altında  
   → RSI 28’in altı genelde **oversold** kabul edilir; birçok stratejide bu bölge **alım** için kullanılır. Sizde ise **satış** tetikleniyor; dip fiyattan çıkılıyor.

3. **Order book baskısı:** **orderBookPressure < -0.3** **ve** fiyat girişin altında  
   → Kısa süreli satış baskısı yeterince güçlü olunca dump sayılıyor.

Sonuç: **SL/TP hiç devreye girmeden** sistem “risk var” deyip pozisyonu kapatıyor. Bu yüzden:
- **SL** (zarar kes) seviyesine **hiç** gelinmiyor; daha yukarıda, daha küçük zararla EMERGENCY_DUMP ile çıkılıyor.
- **TP** (kar hedefi) seviyesine **hiç** ulaşılamıyor; fiyat oraya gelmeden dump ile satılıyor.

### 2.2 Al/Sat “ayarlı” değil gibi görünmesinin nedeni

- **SL/TP atanıyor:** İlk atama ve Trade Memory snapshot’ları logda mevcut (SL/TP ilk atama, tarama güncelleme).
- **Kademe limit emirleri güncelleniyor:** Kademe 2/3 limit fiyatları sürekli güncelleniyor (BONKUSDT’te çok sık KADEME_LIMIT_GUNCELLEME).

Yani “al/sat ayarı” teknik olarak yapılıyor; ancak **kapanış kararı** SL/TP’ye bırakılmıyor. Kapanışı **sadece EMERGENCY_DUMP** veriyor. Bu da:
- SL/TP’nin işe yaramıyor gibi görünmesine,
- Kar hedeflerine hiç ulaşılamamasına,
- Hep küçük/orta zararla erken çıkılmasına neden oluyor.

### 2.3 Kısa süreli volatilite

- 17 dk, 26 dk, 37 dk gibi sürelerde pozisyon kapatılıyor.
- Bu sürelerde fiyat genelde henüz TP’ye veya net bir trende ulaşmıyor; bir dalgalanmada skor/RSI/pressure kötüleşince dump tetikleniyor.

---

## 3. Hata ve Risk Özeti

| Hata / Risk | Açıklama |
|-------------|----------|
| Dump koşulu çok hassas | Score < 45 veya C rating + zararda → hemen sat. Geçici düşüşlerde çok erken kesim. |
| RSI < 28 = satış | Oversold bölge satış için kullanılıyor; dip fiyattan çıkış, kar potansiyeli kaybı. |
| Minimum tutma süresi yok | Pozisyon açıldıktan 10–15 dk sonra bile dump tetiklenebiliyor; SL/TP’ye zaman kalmıyor. |
| SL/TP devre dışı kalıyor | Kapanış hep EMERGENCY_DUMP; SL/TP seviyeleri fiilen kullanılmıyor. |

---

## 4. Ne Yapmamız Lazım? (Aksiyon Planı)

### 4.1 EMERGENCY_DUMP’ı yumuşatmak (öncelikli)

1. **Minimum tutma süresi:**  
   Pozisyon açıldıktan sonra en az **X dakika** (örn. 30–45 dk) geçmeden EMERGENCY_DUMP tetiklenmesin. Böylece SL/TP’ye zaman tanınır.

2. **Skor eşiğini düşürmek:**  
   Score < 45 yerine örn. **Score < 35** veya **Score < 30**; sadece gerçekten sert çöküşte dump.

3. **RSI kuralını kaldırmak veya tersine çevirmek:**  
   RSI < 28 + zarar → satış kuralı **kaldırılmalı** veya sadece **çok büyük düşüş** (örn. %5+) ile birlikte kullanılmalı. RSI oversold’da otomatik satış yapılmamalı.

4. **Order book pressure eşiğini sıkılaştırmak:**  
   orderBookPressure < -0.3 yerine örn. **< -0.5** veya **-0.6**; sadece belirgin satış baskısında dump.

### 4.2 SL/TP’nin gerçekten çalışmasını sağlamak

- Background serviste **önce** fiyatın SL veya TP’ye gelip gelmediği kontrol edilsin; **sonra** (gerekirse) dump koşulu çalışsın.
- Dump koşulu, **SL’in altında** veya **ciddi skor/rating çöküşü** gibi daha sert kriterlerle sınırlansın; böylece normal SL/TP kapanışları artar.

### 4.3 İzleme ve test

- Yeni parametrelerle (min süre, yeni skor/RSI/pressure eşikleri) 1–2 hafta log toplayın.
- Logda **TP_TETIKLENDI** ve **SL_TETIKLENDI** kapanışlarının artıp **EMERGENCY_DUMP** sayısının azalıp azalmadığını kontrol edin.
- Kar/zarar dağılımını (TP ile kar, SL ile sınırlı zarar) raporlayın.

---

## 5. Sonuç

- **Neden kar edemiyoruz:** Tüm kapanışlar EMERGENCY_DUMP ile; TP’ye hiç ulaşılmıyor, SL de kullanılmıyor. Dump koşulu çok erken ve hassas.
- **Neden al/sat “ayarlı” değil gibi:** SL/TP atanıyor ama kapanış kararı dump’a bırakıldığı için SL/TP etkisiz kalıyor.
- **Ne yapmalı:** Dump’ı yumuşat (min süre, daha düşük skor eşiği, RSI kuralını kaldır/sınırla, pressure eşiğini sıkılaştır); SL/TP’nin öncelikli çalışmasını sağla; sonucu log ile izle.

Bu rapor, projedeki **PositionService.DetectDumpCondition** ve **RunPortfolioScanAsync** (EMERGENCY_DUMP) mantığına göre üretilmiştir.
