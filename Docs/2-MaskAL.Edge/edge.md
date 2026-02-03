Süper, şimdi Governance’dan sonra gelen en kritik ikinci katmanı
aynı netlikte, bir kere kur – bir daha tartışma çıkmasın diye oluşturuyorum.
Aşağıdaki anlatım kurumsal mimari doküman seviyesindedir.
“Class mı, web mi, middleware mi?” sorularının hepsi kapalıdır.
________________________________________
2️⃣ API GATEWAY & EDGE KATMANI
(Edge / Zero Trust Entry Layer)
Solution / Proje Adı:
MaskAL.Edge
________________________________________
🎯 BU KATMANIN MUTLAK AMACI
📌 Sisteme giren çıkan TÜM trafik buradan geçer
📌 Zero Trust burada başlar
📌 Hiçbir servis “ben doğrudan açıldım” diyemez
Bu katman:
•	❌ Business logic çalıştırmaz
•	❌ Domain entity tanımaz
•	❌ DB ile konuşmaz
•	❌ “iş yapmaz”
✅ Kim konuşabilir, ne kadar konuşabilir, hangi hızda konuşabilir, hangi versiyonla konuşabilir → bunu belirler
________________________________________
🧠 KATMANIN SİSTEMDEKİ YERİ
INTERNET / CLIENT / MOBILE / 3rd PARTY
              │
              ▼
┌──────────────────────────────┐
│      MaskAL.Edge             │  ← ZERO TRUST BAŞLANGICI
└────────────▲─────────────────┘
             │
┌────────────┴─────────────────┐
│  Application / API Services  │
└────────────▲─────────────────┘
             │
┌────────────┴─────────────────┐
│      Domain / Core           │
└──────────────────────────────┘
🔒 Edge geçilmeden içeri kimse giremez
İç servisler bile (internal call) bu kurallara tabidir
________________________________________
📦 PROJE İÇ YAPISI (SON HAL)
MaskAL.Edge
│
├── ApiGateway
│   ├── Routing
│   ├── RateLimiting
│   ├── Throttling
│   └── Versioning
│
├── EdgeSecurity
│   ├── WAF
│   ├── DDoSProtection
│   └── BotDefense
│
├── IdentityProxy
│   └── TokenValidation
│
└── AuditEdge
Aşağıda her klasör için:
•	Ne yapar
•	Class mı / Middleware mi / Web mi
•	Kim kullanır
•	Kim ASLA kullanamaz
________________________________________
1️⃣ ApiGateway
🎯 Amaç
Tüm isteklerin tek kapıdan doğru servise yönlendirilmesi
•	Route mapping
•	API version resolve
•	Internal / external ayrımı
•	Canary / blue-green routing
________________________________________
📂 Yapı
ApiGateway
├── Routing
│   ├── RouteDefinition.cs
│   ├── RouteResolver.cs
│   └── IRoutePolicy.cs
│
├── RateLimiting
│   ├── RateLimitRule.cs
│   ├── RateLimitMiddleware.cs
│   └── IRateLimitPolicy.cs
│
├── Throttling
│   ├── ThrottleRule.cs
│   └── ThrottleMiddleware.cs
│
└── Versioning
    ├── ApiVersion.cs
    └── VersionResolver.cs
________________________________________
🧱 Class mı?
✅ Middleware + Policy Class
Bu katman ASP.NET Core Middleware olarak çalışır.
________________________________________
🧩 Örnek – Rate Limit Rule
public class RateLimitRule
{
    public string ClientType { get; set; }
    public int RequestsPerMinute { get; set; }
    public bool IsHardLimit { get; set; }
}
________________________________________
🔥 Altın Kural
❌ Rate limit tanımı olmayan client → içeri giremez
________________________________________
2️⃣ EdgeSecurity
🎯 Amaç
Sistemi daha Application’a gelmeden korumak
Burada engellenen istek asla logice ulaşmaz.
________________________________________
📂 Yapı
EdgeSecurity
├── WAF
│   ├── WafRule.cs
│   └── WafMiddleware.cs
│
├── DDoSProtection
│   ├── DdosPolicy.cs
│   └── TrafficAnalyzer.cs
│
└── BotDefense
    ├── BotSignature.cs
    └── BotDetectionMiddleware.cs
________________________________________
🧱 Class mı?
✅ Middleware + Stateless Analyzer
________________________________________
🧩 Örnek – WAF Rule
public class WafRule
{
    public string Pattern { get; set; }
    public string Description { get; set; }
    public bool IsBlocking { get; set; }
}
________________________________________
⚠️ Kritik Not
SQL Injection, XSS, prompt injection gibi saldırılar
burada ölür
________________________________________
3️⃣ IdentityProxy
🎯 Amaç
Zero Trust’in gerçek başladığı yer
“Kim olduğunu söylüyorsun” değil
“Kanıtla”
________________________________________
📂 Yapı
IdentityProxy
└── TokenValidation
    ├── TokenValidator.cs
    ├── TokenClaims.cs
    ├── TokenTrustLevel.cs
    └── IIdentityPolicy.cs
________________________________________
🧱 Class mı?
✅ Middleware + Policy
________________________________________
🧩 Örnek – Token Validator
public class TokenValidator
{
    public bool Validate(string token, out TokenClaims claims)
    {
        // signature, expiry, issuer, audience
        return true;
    }
}
________________________________________
🔐 Zero Trust Kuralı
Token var ≠ Güven var
Token →
•	Scope
•	Trust level
•	Client type
•	Context
ile değerlendirilir
________________________________________
4️⃣ AuditEdge
🎯 Amaç
Edge seviyesinde her şeyin izlenebilirliği
•	Kim geldi
•	Nereden geldi
•	Ne istedi
•	Ne kadar süre kaldı
•	Neden reddedildi
________________________________________
📂 Yapı
AuditEdge
├── EdgeAuditRecord.cs
├── EdgeAuditLevel.cs
├── IAuditSink.cs
└── EdgeAuditMiddleware.cs
________________________________________
🧩 Örnek
public class EdgeAuditRecord
{
    public string RequestId { get; set; }
    public string ClientIp { get; set; }
    public string Route { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsAllowed { get; set; }
}
________________________________________
📌 Önemli
•	KVKK / GDPR uyumlu
•	PII maskeleme kuralları → Governance’tan gelir
________________________________________
❓ BU BİR WEB PROJESİ Mİ?
✅ EVET – AMA UI YOK
Bu proje genelde:
ASP.NET Core Web API
şeklinde ayağa kalkar ama:
•	❌ Controller yazılmaz
•	❌ Business endpoint yok
•	❌ Swagger expose edilmez
Sadece Middleware pipeline vardır.
________________________________________
🧠 KATMAN KURALLARI (DEĞİŞMEZ)
Kural	Açıklama
Tüm trafik buradan geçer	İç servisler dahil
Zero Trust	Varsayılan = RED
Auth burada	Aşağı katman token doğrulamaz
Rate limit burada	Service’ler rate limit bilmez
Audit burada	Sonradan “kim yaptı?” sorusu olmaz
________________________________________
🧠 GOVERNANCE İLE BAĞLANTI
Governance	Edge
CompliancePolicies	AuditEdge
VendorManagement	ApiGateway Routing
AI Governance	Prompt / payload WAF
RiskRegistry	DDoS + Bot rules
________________________________________
🚀 SON SÖZ
Bu Edge katmanı düzgün kurulursa:
•	DDoS yediğinde servisler ayakta kalır
•	SPK log istediğinde tek kaynaktan verirsin
•	“Bu çağrı neden reddedildi?” sorusu cevapsız kalmaz
•	Zero Trust gerçekten laf değil sistem olur
________________________________________
İstersen bir sonraki adımda:
•	3️⃣ Identity & Access Management (IAM) katmanı
•	Edge → Application çağrı kontratları
•	Internal service-to-service Zero Trust
hangisinden devam edelim?

