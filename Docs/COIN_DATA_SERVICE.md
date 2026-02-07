# Coin Veri Servisi — Kullanım ve API Dokümantasyonu

Bu doküman, **Coin Veri Servisi** sayfası ve arkasındaki API uç noktalarının nasıl çalıştığını, hangi parametrelerle çağrılabileceğini ve dönen verilerin formatını açıklar. Servis, Binance REST API üzerinden coin fiyatları, mum (OHLCV), emir defteri ve işlem geçmişi verilerini parametre ile sunar.

---

## 1. Servis Sayfası (View)

- **URL:** `/CoinData/Index`
- **Amaç:** Tarayıcıdan parametre girip tek tıkla API çağrısı yapmak ve sonuçları tablo / ham JSON olarak görmek.

Sayfada:

- **Parametreler:** Sembol, mum aralığı (interval), mum sayısı, derinlik (order book limit), işlem sayısı.
- **Butonlar:** Ticker (24s), Ticker Tümü, Fiyat, Mum (Klines), Emir Defteri, Son İşlemler, **Full (hepsi)**.
- **Semboller:** İsteğe bağlı sembol listesini `Api/Symbols` ile çekip kullanabilirsiniz.
- **Sonuç:** Seçilen uç noktaya göre tablo veya ham JSON; “JSON Kopyala” ile panoya alınabilir.

Tüm istekler **GET** ile yapılır; parametreler query string ile gönderilir.

---

## 2. API Taban URL’i

Uygulamanın çalıştığı adrese göre:

- Yerel: `https://localhost:5xxx/CoinData/Api/...`
- Canlı: `https://&lt;domain&gt;/CoinData/Api/...`

Aşağıdaki örneklerde `{base}` = `/CoinData/Api` kabul edilmiştir.

---

## 3. Uç Noktalar ve Parametreler

### 3.1 Ticker (24 saatlik özet — tek sembol)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/Ticker` |
| **Parametre** | `symbol` (zorunlu). Örn: `BTCUSDT` |

**Örnek:**  
`GET /CoinData/Api/Ticker?symbol=BTCUSDT`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "data": {
    "symbol": "BTCUSDT",
    "lastPrice": 43250.50,
    "priceChange": 1200.25,
    "priceChangePercent": 2.85,
    "highPrice": 43500,
    "lowPrice": 41800,
    "volume": 25000.5,
    "quoteVolume": 1080000000,
    "openTime": 1738857600000,
    "closeTime": 1738944000000,
    "count": 150000,
    "lastUpdateTime": "2026-02-07T12:00:00Z"
  }
}
```

---

### 3.2 Ticker Tümü (tüm veya quote’a göre filtrelenmiş)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/TickerAll` |
| **Parametre** | `quote` (isteğe bağlı). Örn: `USDT` → sadece `*USDT` çiftleri. |

**Örnek:**  
`GET /CoinData/Api/TickerAll`  
`GET /CoinData/Api/TickerAll?quote=USDT`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "count": 450,
  "data": [
    {
      "symbol": "BTCUSDT",
      "lastPrice": 43250.50,
      "priceChangePercent": 2.85,
      "highPrice": 43500,
      "lowPrice": 41800,
      "volume": 25000.5,
      ...
    }
  ]
}
```

---

### 3.3 Fiyat (anlık)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/Price` |
| **Parametre** | `symbol` (zorunlu). |

**Örnek:**  
`GET /CoinData/Api/Price?symbol=ETHUSDT`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "symbol": "ETHUSDT",
  "price": 2280.75
}
```

---

### 3.4 Klines (mum verisi — grafik davranışı)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/Klines` |
| **Parametreler** | `symbol` (zorunlu), `interval` (varsayılan: `1h`), `limit` (varsayılan: 100, max: 1000). |

**Interval değerleri:**  
`1m`, `3m`, `5m`, `15m`, `30m`, `1h`, `2h`, `4h`, `6h`, `8h`, `12h`, `1d`, `3d`, `1w`, `1M`

**Örnek:**  
`GET /CoinData/Api/Klines?symbol=BTCUSDT&interval=1h&limit=100`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "count": 100,
  "data": [
    {
      "symbol": "BTCUSDT",
      "interval": "1h",
      "openTime": 1738857600000,
      "openTimeUtc": "2026-02-07T12:00:00Z",
      "open": 43000,
      "high": 43200,
      "low": 42900,
      "close": 43100,
      "volume": 1200.5,
      "closeTime": 1738861199999,
      "quoteVolume": 51800000,
      "numberOfTrades": 5000,
      "takerBuyBaseVolume": 600.25,
      "takerBuyQuoteVolume": 25900000
    }
  ]
}
```

Grafik davranışı için `open`, `high`, `low`, `close`, `volume` ve `openTimeUtc` / `openTime` kullanılabilir.

---

### 3.5 Order Book (emir defteri)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/OrderBook` |
| **Parametreler** | `symbol` (zorunlu), `limit` (varsayılan: 50). İzin verilen: 5, 10, 20, 50, 100, 500, 1000. |

**Örnek:**  
`GET /CoinData/Api/OrderBook?symbol=BTCUSDT&limit=50`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "data": {
    "symbol": "BTCUSDT",
    "lastUpdateId": 1234567890,
    "timestamp": "2026-02-07T12:00:00Z",
    "imbalance": 1.05,
    "bids": [
      { "price": 43200, "quantity": 1.5 }
    ],
    "asks": [
      { "price": 43201, "quantity": 2.0 }
    ]
  }
}
```

`imbalance`: İlk 10 seviye alış/satış hacim oranı; >1 alım baskısı, <1 satım baskısı anlamına gelir.

---

### 3.6 Trades (son işlemler)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/Trades` |
| **Parametreler** | `symbol` (zorunlu), `limit` (varsayılan: 100, max: 1000). |

**Örnek:**  
`GET /CoinData/Api/Trades?symbol=BTCUSDT&limit=100`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "count": 100,
  "data": [
    {
      "symbol": "BTCUSDT",
      "id": 987654321,
      "price": 43250.25,
      "quantity": 0.05,
      "time": 1738861200000,
      "timeUtc": "2026-02-07T13:00:00Z",
      "side": "BUY",
      "isBuyerMaker": false,
      "isBestMatch": true
    }
  ]
}
```

---

### 3.7 Full (tek istekte hepsi)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/Full` |
| **Parametreler** | `symbol` (zorunlu), `interval` (varsayılan: `1h`), `klineLimit` (varsayılan: 100), `depthLimit` (varsayılan: 50), `tradeLimit` (varsayılan: 100). |

Aynı anda **ticker, anlık fiyat, klines, order book ve son işlemler** döner. Grafik ve detay sayfaları için tek çağrıda tüm veriyi almak için uygundur.

**Örnek:**  
`GET /CoinData/Api/Full?symbol=BTCUSDT&interval=4h&klineLimit=100&depthLimit=50&tradeLimit=100`

**Başarılı yanıt (200):**  
`ticker`, `price`, `klines`, `orderBook`, `trades` alanlarını içeren tek bir JSON; yapı yukarıdaki ilgili uç noktalarla uyumludur.

---

### 3.8 Symbols (sembol listesi)

| Özellik | Değer |
|--------|--------|
| **URL** | `GET {base}/Symbols` |
| **Parametre** | `quote` (isteğe bağlı, varsayılan: `USDT`). Dönen semboller bu quote ile biter. |

Sonuç **2 dakika** süreyle önbelleğe alınır.

**Örnek:**  
`GET /CoinData/Api/Symbols`  
`GET /CoinData/Api/Symbols?quote=BTC`

**Başarılı yanıt (200):**

```json
{
  "success": true,
  "count": 450,
  "data": ["BTCUSDT", "ETHUSDT", ...]
}
```

---

## 4. Hata Yanıtları

- **400 Bad Request:** Eksik veya geçersiz parametre (örn. `symbol` yok). Body: `{ "success": false, "error": "symbol gerekli." }`
- **500 Internal Server Error:** Binance hatası veya ağ hatası. Body: `{ "success": false, "error": "<mesaj>" }`

Tüm başarılı yanıtlarda `success: true` ve veri `data` (veya Full’da doğrudan alanlar) içinde gelir.

---

## 5. Özet Tablo

| Uç nokta | Parametreler | Açıklama |
|----------|--------------|----------|
| **Ticker** | symbol | Tek sembol 24s özet |
| **TickerAll** | quote (opsiyonel) | Tüm veya quote’a göre ticker listesi |
| **Price** | symbol | Anlık fiyat |
| **Klines** | symbol, interval, limit | Mum verisi (grafik) |
| **OrderBook** | symbol, limit | Emir defteri |
| **Trades** | symbol, limit | Son işlemler |
| **Full** | symbol, interval, klineLimit, depthLimit, tradeLimit | Ticker + Fiyat + Klines + OrderBook + Trades |
| **Symbols** | quote (opsiyonel) | Sembol listesi (önbellekli) |

---

## 6. Harici Kullanım

API’ye tarayıcı dışından (Postman, curl, başka bir uygulama) erişirken:

- Uygulama **kimlik doğrulama** (cookie) kullanıyorsa, isteklerin oturum açmış kullanıcıya ait cookie ile gönderilmesi gerekir.
- Sadece GET kullanılır; parametreler her zaman **query string** ile iletilir.

Örnek (curl, cookie ile):

```bash
curl -b "Cookies..." "https://localhost:5001/CoinData/Api/Full?symbol=BTCUSDT&interval=1h&klineLimit=100"
```

Bu doküman, Coin Veri Servisi’nin davranışını ve API sözleşmesini tek referans olarak kullanmanız için yeterlidir.
