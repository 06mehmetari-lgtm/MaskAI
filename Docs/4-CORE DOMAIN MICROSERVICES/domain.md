Tamam, şimdi kafada %0 soru işareti kalacak şekilde
tek düzen – tek standart – tüm domainler aynı formatta yeniden düzenliyorum.
Aşağıdaki yapı NET:
•	Her domain = 1 microservice
•	Her microservice = tek root klasör
•	Altındaki her başlık = ayrı klasör
•	İçeride Domain / Application / Infrastructure ayrımı korunur
________________________________________
4️⃣ CORE DOMAIN MICROSERVICES
(DDD + Clean Architecture – TEK TİP YAPI)
________________________________________
🧠 ALTIN KURAL (BUNDAN SAPMA YOK)
MaskAL.Domain.{X}
│
├── Domain
├── Application
├── Infrastructure
└── Contracts
Alt işlevler (PriceIngestion, OrderBook vs.)
→ BU KATMANLARIN İÇİNDE klasör olarak yer alır, ayrı proje olmaz.
________________________________________
4.1 📈 Market & Price Intelligence
MaskAL.Domain.Market
MaskAL.Domain.Market
│
├── Domain
│   ├── PriceIngestion
│   │   ├── ValueObjects
│   │   ├── Events
│   │   └── Services
│   │
│   ├── OrderBook
│   │   ├── Aggregates
│   │   ├── Entities
│   │   └── Events
│   │
│   ├── DepthAnalytics
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── VolatilityEngine
│   │   ├── Services
│   │   ├── ValueObjects
│   │   └── Events
│   │
│   ├── LiquidityMonitor
│   │   ├── Services
│   │   ├── ValueObjects
│   │   └── Events
│   │
│   └── MarketAnomalyDetector
│       ├── Services
│       ├── ValueObjects
│       └── Events
│
├── Application
│   ├── PriceIngestion
│   │   └── IngestPriceTickUseCase.cs
│   │
│   ├── OrderBook
│   │   └── UpdateOrderBookUseCase.cs
│   │
│   └── Analytics
│       └── RunMarketAnalyticsUseCase.cs
│
├── Infrastructure
│   ├── MarketDataProviders
│   ├── Persistence
│   └── Messaging
│
└── Contracts
    └── Events
________________________________________
4.2 📰 News, KAP & Sentiment Intelligence
MaskAL.Domain.News
MaskAL.Domain.News
│
├── Domain
│   ├── KapIntegration
│   │   ├── Entities
│   │   ├── ValueObjects
│   │   └── Events
│   │
│   ├── NewsAggregation
│   │   ├── Entities
│   │   ├── Services
│   │   └── Events
│   │
│   ├── SocialMediaFeed
│   │   ├── Entities
│   │   ├── Services
│   │   └── Events
│   │
│   ├── NLPProcessing
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── SentimentScoring
│   │   ├── Services
│   │   ├── ValueObjects
│   │   └── Events
│   │
│   └── EventDrivenSignals
│       ├── Services
│       └── Events
│
├── Application
│   ├── NewsIngestion
│   ├── SentimentAnalysis
│   └── SignalGeneration
│
├── Infrastructure
│   ├── NewsProviders
│   ├── NLPAdapters
│   └── Messaging
│
└── Contracts
    └── Events
________________________________________
4.3 💱 Trading & Execution Engine
MaskAL.Domain.Trading
MaskAL.Domain.Trading
│
├── Domain
│   ├── OrderManagement
│   │   ├── Aggregates
│   │   ├── Entities
│   │   └── Events
│   │
│   ├── ExecutionEngine
│   │   ├── Services
│   │   └── Events
│   │
│   ├── MatchingLogic
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── RiskChecks
│   │   ├── Services
│   │   └── Policies
│   │
│   ├── SlippageControl
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── CircuitBreaker
│   │   ├── Services
│   │   └── Events
│   │
│   └── SimulationEngine
│       ├── Services
│       └── ValueObjects
│
├── Application
│   ├── PlaceOrder
│   ├── CancelOrder
│   ├── ExecuteTrade
│   └── Simulation
│
├── Infrastructure
│   ├── ExchangeAdapters
│   ├── Persistence
│   └── Messaging
│
└── Contracts
    └── Events
________________________________________
4.4 💼 Portfolio & Wealth Intelligence
MaskAL.Domain.Portfolio
MaskAL.Domain.Portfolio
│
├── Domain
│   ├── PositionManagement
│   │   ├── Aggregates
│   │   ├── Entities
│   │   └── Events
│   │
│   ├── PnLCalculation
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── RiskExposure
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── AssetAllocation
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   ├── PerformanceAnalytics
│   │   ├── Services
│   │   └── ValueObjects
│   │
│   └── TaxEstimation
│       ├── Services
│       └── Policies
│
├── Application
│   ├── PortfolioQuery
│   ├── Rebalancing
│   └── Reporting
│
├── Infrastructure
│   ├── Persistence
│   ├── MarketDataAdapters
│   └── Messaging
│
└── Contracts
    └── Events
________________________________________
🧠 EN NET ÖZET (TEK CÜMLE)
Her domain = tek microservice,
her microservice = tek root klasör,
alt başlıklar = domain içi klasör,
class’lar bu klasörlerin içinde.
Bu yapıdan sonra:
•	“Bunu nereye koyacağız?” sorusu biter
•	Yeni developer 5 dakikada adapte olur
•	DDD + Clean Architecture bozulmaz
________________________________________
İstersen bir sonraki adımda:
•	Birebir .NET solution + csproj isimleri
•	Bu domainlerin event contract’ları
•	Hangi katman internal / public olacak
hangisinden devam edelim?

