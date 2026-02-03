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

## 🚀 Kurulum ve Başlangıç

### Gereksinimler
- .NET SDK 8.0+
- Docker Desktop
- Visual Studio 2022

### Çalıştırma
Proje ana dizininde terminali açın:

```bash
# Bağımlılıkları yükle
dotnet restore

# Projeyi derle
dotnet build

# Altyapıyı (Docker) ayağa kaldır
docker-compose up -d

<img width="1269" height="552" alt="image" src="https://github.com/user-attachments/assets/29840d65-6a15-47b3-b053-b265cfa2b16a" />

