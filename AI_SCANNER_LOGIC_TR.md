# MaskAI: Kuantum Tarayıcı ve Yapay Zeka Analiz Mantığı

Bu döküman, MaskAI Scanner (Tarayıcı) sayfasındaki verilerin hangi aşamalardan geçerek önünüze geldiğini, kullanılan teknik formasyonları ve başarı ihtimallerinin nasıl hesaplandığını detaylandırır.

---

## 1. Veri Süzgeç Aşamaları (Multi-Layer Pipeline)

Sistem bir coini "Potansiyel" olarak işaretlemeden önce 6 ana aşamadan geçirir:

### Aşama 1: Multi-Timeframe Veri Toplama
Bot, Binance üzerinden eş zamanlı olarak seçili coinin **1 dakikalık, 5 dakikalık, 1 saatlik ve 4 saatlik** mum verilerini (OHLCV) ve anlık Emir Defterini (Orderbook) çeker.

### Aşama 2: Kuantum Gürültü Temizleme (Kalman Filtresi)
Fiyat hareketlerindeki anlamsız dalgalanmaları (gürültüleri) temizlemek için kurumsal düzeyde **Kalman Filtreleme** algoritması kullanılır. Bu, trendin gerçek yönünü daha net görmemizi sağlar.

### Aşama 3: İstatistiksel Normalizasyon (Z-Score)
Fiyatın tarihsel ortalamasından ne kadar saptığı **Robust Z-Score** ile ölçülür. -1.5 altı "istatistiksel dip", +1.5 üstü "istatistiksel zirve" olarak değerlendirilir.

### Aşama 4: Kurumsal İndikatör Füzyonu (Ensemble Scoring)
Aşağıdaki indikatörler ağırlıklı bir modelle birleştirilir:
- **Ichimoku Bulutu (15%)**: Trendin kurumsal onay durumu.
- **RSI & Momentum (10%)**: Aşırı alım/satım bölgeleri.
- **Orderbook Imbalance (10%)**: Alıcı ve satıcı emirlerinin tahtadaki baskınlık oranı.
- **Lineer Regresyon & R2 (15%)**: Trendin ne kadar "pürüzsüz" ve güvenilir olduğu.
- **Hacim Analizi (RVOL) (10%)**: Hacmin normalin ne kadar üzerinde olduğu.

### Aşama 5: Dinamik Risk Yönetimi
**ATR (Average True Range)** kullanılarak coinin volatilitesine göre en uygun **Zarar Durdur (Stop-Loss)** ve **Kâr Al (Take-Profit)** seviyeleri milisaniyeler içinde hesaplanır.

### Aşama 6: Kurumsal Derecelendirme (AAA-C)
Tüm verilerin sonucunda coin bir sınıfa atanır:
- **AAA**: En yüksek güven. Tüm teknik ve matematiksel modeller onaylı.
- **AA**: Güçlü sinyal. Trend uyumu tam.
- **A**: Güvenilir. Standart işlem fırsatı.

---

## 2. Desteklenen Teknik Formasyonlar

Tarayıcı motoru, her mum kapanışında otomatik olarak aşağıdaki formasyonları tarar:

| Formasyon | Anlamı | Beklenen Yön |
| :--- | :--- | :--- |
| **Bullish Engulfing** | Yutan Boğa. Önceki düşüş mumunu tamamen kapsayan büyük artış. | **YÜKSELİŞ** |
| **Hammer (Çekiç)** | Fiyatın dipleşip hızla geri toplandığını gösteren uzun alt iğneli mum. | **YÜKSELİŞ** |
| **Morning Star** | Üç mumluk dönüş formasyonu. Karanlıktan çıkışı temsil eder. | **YÜKSELİŞ** |
| **Bearish Engulfing** | Yutan Ayı. Önceki yükseliş trendini bitiren güçlü satış. | **DÜŞÜŞ** |
| **Shooting Star** | Zirvede oluşan, satıcıların baskın geldiğini gösteren ters çekiç. | **DÜŞÜŞ** |
| **Doji** | Piyasa kararsızlığı. Genellikle büyük bir kırılımın habercisidir. | **KIRILIM** |

---

## 3. Doğru Bilme İhtimali ve İstatistiksel Mantık

Sistemdeki **"AI Puanı"**, aslında coinin o yöndeki hareketine dair **istatistiksel olasılık yüzdesidir.**

### Başarı Olasılığı Hesaplaması:
- **AI Puanı 85 ve üzeri (AAA)**: Modelin geçmiş test verileri ve anlık indikatör uyumuna göre başarının **%85 ve üzerinde** olduğunu öngördüğü "Elite" sinyallerdir.
- **Beklenen Değer (EV)**: Hesaplanan her sinyal için bir EV (Expected Value) değeri üretilir. Sadece **EV > 0** olan (yani matematiksel olarak uzun vadede kazandıran) coinler süzgeçten geçer.

### Olasılığı Artıran Faktörler:
1. **R2 Değeri**: Eğer R2 > 0.75 ise fiyatın tesadüfi değil, kararlı bir matematiksel trendde olduğu kesinleşir.
2. **Kumo Breakout**: Fiyat Ichimoku bulutunun üzerine çıktığında kurumsal alıcıların devreye girdiği kabul edilir ve olasılık artar.
3. **Kelly Kriteri**: Sistem, olasılığa göre kasanızın yüzde kaçıyla (Optimal f) işlem yapmanız gerektiğini de hesaplar.

---

**Özetle:** MaskAI bir "tahmin" makinesi değil, **istatistiksel bir süzgeçtir.** Binlerce veriyi saniyeler içinde tarayarak kumar oynamak yerine matematiksel avantajı (Edge) sizin tarafınıza çeker.
