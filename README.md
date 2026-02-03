🏗️ FAZ 1: Temel Omurga ve Yönetişim (The Foundation)Yazılım katmanlarından önce "kurallar" ve "iletişim hattı" kurulmalıdır. Bu faz tamamlanmadan mikroservis yazmak, ileride büyük refactoring sancıları doğurur.Governance (Katman 1): Mimari Karar Kayıtları (ADR) oluşturulur. .NET standartları, isimlendirme kuralları ve klasör yapısı netleştirilir.Cloud & Resilience (Katman 11): CI/CD pipeline'ları, Docker ve Kubernetes (K8s) ortamı hazırlanır. "Hello World" servisi deploy edilir.Event Platform (Katman 6): Kafka cluster'ı ayağa kaldırılır. Servisler arası asenkron iletişim protokolleri (Protobuf/Avro) belirlenir.Data Platform (Katman 7): PostgreSQL ve TimeSeriesDB (InfluxDB) cluster yapıları kurulur.

🔐 FAZ 2: Güvenlik ve Giriş Kapısı (The Gatekeeper)İş mantığına geçmeden önce, sisteme kimin girebileceği ve trafiğin nasıl yönetileceği çözülmelidir.Identity Authority (Katman 3): OAuth2/OpenID ve IdentityServer kurulumu. KYC ve AML süreçlerinin mock servisleri.Edge & API Gateway (Katman 2): Rate limiting ve Throttling kuralları. Gateway üzerinden Identity servisine yönlendirme.Observability (Katman 8): Merkezi loglama (ELK/Grafana Loki) ve Tracing (Jaeger/Tempo) devreye alınır. Güvenlik ihlallerini izlemek için şarttır.

🧠 FAZ 3: Çekirdek İş Alanları (The Core Business)Platformun "para kazanan" ve "değer üreten" kısmıdır. Sıralama veri akışına göredir.Market Intelligence (Katman 4.1): En temel katman budur. Fiyat gelmezse işlem yapılamaz. WebSocket entegrasyonları ve Ingestor'lar yazılır.Trading Engine (Katman 4.3): Fiyat verisiyle tetiklenen eşleştirme motoru ve emir yönetimi.Portfolio Intelligence (Katman 4.4): İşlem sonrası varlık güncellemeleri ve PnL hesaplamaları.News & Sentiment (Katman 4.2): Piyasa verisine ek olarak haber akışlarının entegrasyonu.

🤖 FAZ 4: Zeka ve Analitik (The Brain)Veri biriktiğine göre artık yapay zeka ve derinlemesine analiz devreye girebilir.AI Platform (Katman 5): Feature Store'un doldurulması, model eğitim süreçleri ve en önemlisi XAI (Açıklanabilir AI) entegrasyonu.Data Platform - OLAP (Katman 7 - Devamı): Veri ambarı (Data Warehouse) ve BI modellerinin inşası.Regulation & Law (Katman 10): Otomatik raporlama motorları ve risk uyarı sistemlerinin AI çıktılarıyla beslenmesi.

📱 FAZ 5: Deneyim ve Dayanıklılık (The Face & Shield)Sistemin dış dünyaya açılan yüzü ve stres testleri.Experience (Katman 9): Web, Mobil ve Analist panellerinin (UI/UX) Core API'lara bağlanması.QA & Chaos Engineering (Katman 12): Sistemin yük altında nasıl davrandığının testi (JMeter/K6) ve Chaos Monkey benzeri yapılarla resilience testi.Operation & Support (Katman 13): SLA takibi, destek merkezi ve operasyonel playbook'ların netleşmesi.

Sıra,Faz,Odak Noktası,Kritik Çıktı
1,Foundation,Infrastructure & Event Bus,Servislerin birbirini görmesi ve Kafka hattı.
2,Security,Auth & Gateway,"""Zero Trust"" güvenli giriş."
3,Core,Market & Trading,Gerçek zamanlı veri akışı ve işlem kabiliyeti.
4,Intelligence,AI & Analytics,AI destekli karar destek mekanizmaları.
5,Final,Frontend & Compliance,Kullanıcı arayüzü ve yasal denetim onayı.
Bu sıralama, projenin "çalışan bir iskelet" üzerinden büyümesini sağlar. Örneğin, daha 1. haftada bir servis diğerine Kafka üzerinden mesaj atabiliyor hale gelir (Faz 1).
# 🚀 MaskAL: Next-Generation AI-Driven Financial Intelligence Platform

MaskAL, modern finans dünyasının ihtiyaç duyduğu *Yapay Zeka (AI), **Yüksek Hızlı İşlem (Trading)* ve *Regülasyon (Compliance)* gereksinimlerini tek bir çatıda birleştiren, 13 katmanlı mikroservis tabanlı bir kurumsal platformdur.



## 🏗️ Mimari Katmanlar (Architecture Overview)

Sistem, Domain-Driven Design (DDD) ve Clean Architecture prensiplerine göre 13 ana katmana ayrılmıştır:

1.  *Governance:* Sistemin anayasası ve ortak kuralları.
2.  *Edge:* Güvenlik katmanı ve API Gateway.
3.  *Identity:* Kimlik ve yetki otoritesi.
4.  *Market Intelligence:* Gerçek zamanlı fiyat ve emir defteri analizi.
5.  *News & Sentiment:* NLP destekli haber ve sosyal medya analizi.
6.  *Trading Engine:* Yüksek hızlı emir iletimi ve eşleştirme.
7.  *Portfolio Intelligence:* Varlık yönetimi ve PnL analizi.
8.  *AI Platform:* Explainable AI (XAI) ve Model Registry.
9.  *Event Platform:* Kafka tabanlı olay odaklı (Event-driven) sinir sistemi.
10. *Data Platform:* OLTP/OLAP ve Zaman Serisi veritabanı yönetimi.
11. *Observability:* Metrics, Tracing ve Log merkezi.
12. *Experience:* Trader, Admin ve Auditor arayüzleri.
13. *Regulation & Quality:* SPK/KVKK uyumu ve Kaos mühendisliği.

## 🛠️ Teknoloji Yığını (Tech Stack)

* *Backend:* .NET 8/9, C#, ASP.NET Core Web API
* *AI/ML:* Python, ML.NET, SHAP/LIME (Explainability)
* *Messaging:* Apache Kafka / RabbitMQ
* *Databases:* PostgreSQL (OLTP), InfluxDB (Time-Series), Redis (Cache)
* *DevOps:* Kubernetes, Docker, Terraform
* *Security:* JWT, OAuth2, OpenTelemetry

-----------------------------------------------------------------------------------------------------------------------------------------------------------------
🛡️ MaskAL Enterprise: AI-Driven FinTech & Trading Ecosystem
MaskAL, sadece bir borsa uygulaması değil; yüksek trafikli, regülasyon uyumlu, açıklanabilir yapay zeka (XAI) destekli ve kurumsal düzeyde bir finansal teknoloji ekosistemidir. Bu proje; banka entegrasyonlarından SPK denetimine, 10x trafik ölçeklemesinden felaket kurtarma senaryolarına kadar her detayı barındıran bir "Enterprise Architecture" örneğidir.

🚀 Vizyon ve Temel İlkeler
10x Scalability: Sistemin her parçası, ani piyasa hareketlerinde oluşacak 10 kat fazla trafiği karşılayacak şekilde asenkron ve elastik tasarlanmıştır.

Zero Trust Security: Güvenlik, sistemin kenarında (edge) başlar ve her mikroservis seviyesinde doğrulanır.

AI Explainability (XAI): Yapay zeka bir karar verdiğinde (örneğin "AL" sinyali), bu kararın nedenleri (SHAP/LIME değerleri) hukuksal ve teknik olarak izlenebilir durumdadır.

Regulatory First: KVKK, GDPR ve SPK gereksinimleri projenin üzerine eklenmemiş, projenin çekirdek mimarisine işlenmiştir.

🏗️ 0. Çözüm (Solution) Mimarisi
MaskAL.Enterprise.sln altında toplanan projeler, DDD (Domain Driven Design) ve Clean Architecture prensiplerine sadık kalarak şu hiyerarşide yapılandırılmıştır:

Kod snippet'i
graph TD
    subgraph Layers
        L1[Governance & Management]
        L2[Edge & Security]
        L3[Identity Authority]
        L4[Core Domains]
        L5[AI Platform]
        L6[Event Platform]
        L7[Data Platform]
    end
    L1 --> L2 --> L3 --> L4
    L4 <--> L5
    L4 <--> L6
    L6 <--> L7
🏛️ 1. Strateji & Yönetişim Katmanı (MaskAL.Governance)
Bu katman, projenin "Anayasası"dır. Teknik borcun (Technical Debt) yönetildiği ve mimari kararların kayıt altına alındığı yerdir.

ADR (Architecture Decision Records): "Neden PostgreSQL seçildi?" veya "Neden Kafka kullanıyoruz?" gibi soruların yanıtları ve mimari evrim bu klasörde tutulur.

Risk Registry: Projenin operasyonel ve finansal riskleri, etki düzeyleriyle birlikte tanımlıdır.

AI Governance: Modellerin yaşam döngüsü, tarafsızlık (bias) denetimi ve etik kuralları burada yönetilir.

🌐 2. API Gateway & Edge Katmanı (MaskAL.Edge)
Trafik henüz içeri girmeden önce burada filtrelenir.

Throttling & Rate Limiting: Brute-force saldırıları ve bot trafiği, IP ve Kullanıcı bazlı olarak burada durdurulur.

AuditEdge: Gelen her ham istek, güvenlik denetimi için asenkron olarak loglanır.

Zero Trust Model: "Güvenme, her zaman doğrula" prensibiyle IdentityProxy üzerinden her token anlık kontrol edilir.

🔐 3. Kimlik & Güvenlik Otoritesi (MaskAL.IdentityAuthority)
Finansal güvenliğin kalbidir. Sadece giriş yapmayı değil, kullanıcının gerçek kişi olduğunu ve yasal engelinin olmadığını doğrular.

KYC & AML: Müşterini Tanı (Know Your Customer) ve Kara Para Aklama (Anti-Money Laundering) kontrolleri, banka seviyesinde entegrasyonlarla çalışır.

ABAC (Attribute-Based Access Control): "Sadece X şehrindeki kullanıcılar, mesai saatleri içinde bu işlemi yapabilir" gibi esnek yetkilendirme kuralları işletilir.

🧠 4. Core Domain Microservices (DDD + Clean Architecture)
Sistemin "İş Mantığı" (Business Logic) burada döner. Her mikroservis kendi başına bir devdir.

4.1 Market & Price Intelligence
Gerçek zamanlı piyasa verilerini işler, emir defterini (OrderBook) anlık olarak günceller ve anomalileri (ani dump/pump durumlarını) tespit eder.

4.2 News & Sentiment Intelligence
KAP bildirimlerini, sosyal medyayı ve haber ajanslarını tarar. NLP motoruyla haberin "olumlu/olumsuz" skorunu (Sentiment) belirler.

4.3 Trading & Execution Engine
Matching logic ile alıcı ve satıcıyı saniyenin altında bir hızla eşleştirir. Circuit Breaker mekanizmasıyla piyasadaki aşırı oynaklıklarda sistemi korumaya alır.

4.4 Portfolio & Wealth Intelligence
Kullanıcının varlıklarını yönetir, kâr/zarar (PnL) analizlerini yapar ve vergi tahminleme (Tax Estimation) motoruyla kullanıcıyı bilgilendirir.

🤖 5. AI & Algorithmic Intelligence Platform
Yapay zeka burada sadece bir "kara kutu" değildir. Karar verirken hesap verir.

Feature Store: Veri bilimcilerin modelleri eğitmek için ihtiyaç duyduğu tüm ham veriler burada standardize edilmiştir.

Explainable AI (XAI): Bir algoritma neden "AL" dedi? SHAP ve LIME algoritmalarıyla kararın hangi veri noktasına dayandığı izah edilir.

Backtesting Engine: Bir strateji yayına alınmadan önce, son 10 yılın verisiyle simüle edilir.

📡 6. Event & Streaming Katmanı (MaskAL.EventPlatform)
Sistem bir "monolit" değil, bir "orkestra" gibi çalışır.

Event Sourcing: Veritabanındaki son durumdan ziyade, o duruma nasıl gelindiğinin (tüm event geçmişinin) kaydı tutulur.

Dead Letter Queues (DLQ): İşlenemeyen hatalı event'ler kaybolmaz, manuel veya otomatik müdahale için bu kuyruğa düşer.

📊 7. Data Platform & Storage
Veri, MaskAL için en değerli emtiadır.

Polyglot Persistence: İlişkisel veriler SQL Cluster'da, anlık fiyat hareketleri TimeSeriesDB'de, raporlama verileri ise DataWarehouse'da tutulur.

Encryption at Rest & In-Transit: Veriler dururken ve taşınırken askeri düzeyde şifrelenir.

🔍 8. Observability & Audit
"Neden oldu?" sorusunun yanıtı buradadır.

Distributed Tracing: Bir istek sisteme girdiğinde, 15 farklı mikroservisten geçse bile her adımı tek bir Trace ID ile izlenebilir.

Fraud Monitoring: Şüpheli para hareketleri yapay zeka tarafından anlık olarak izlenir ve alarm üretilir.

⚖️ 10. Regülasyon & Hukuk Katmanı (MaskAL.Regulation)
Teknik mükemmellik yetmez, hukuki güvenlik şarttır.

Disclosure Engine: Yasal olarak yapılması gereken bildirimleri otomatik hazırlar.

Risk Warning System: Kullanıcının risk profiline göre (örneğin agresif yatırımcı mı, korumacı mı?) sistem uyarı mekanizmalarını devreye sokar.

🛠️ Kurulum ve Deployment
Bu proje Kubernetes (K8s) üzerinde, Multi-Region (Çoklu Bölge) desteğiyle çalışacak şekilde yapılandırılmıştır.

Bash
# Bağımlılıkların yüklenmesi
dotnet restore

# Docker image'ların oluşturulması
docker-compose up -d --build

# Kubernetes Deployment
kubectl apply -f k8s/
🤝 Katkıda Bulunma
Bu projenin karmaşıklığı nedeniyle, her katman için ayrı "Maintainer"lar atanmıştır. Lütfen GOVERNANCE.md dosyasını okumadan PR (Pull Request) açmayınız.

📜 Lisans ve Sorumluluk Reddi
Bu platform kurumsal bir altyapıdır. Sistem üzerinden yapılan işlemlerin sorumluluğu kullanıcıya aittir. "Yatırım tavsiyesi değildir" uyarısı, regülasyon motoru tarafından otomatik olarak her ilgili çıktıya eklenmektedir.

Sistem Mimarı Notu: MaskAL, bir yazılım projesinden ziyade, bir güven ekosistemidir. Her satır kod, denetlenebilirlik ve sürdürülebilirlik üzerine inşa edilmiştir.
