# GymCore AI — Software Design Specification

**Belge:** SDS-001 | **Sürüm:** 1.1 | **Tarih:** 14.12.2026 | **Durum:** Approved v1.1
**Hedef teslim:** 14.12.2026 (11–14 Aralık, dört takvim günü)
**Konu:** Yapay zekâ destekli spor salonu üyelik takip sistemi
**Muhatap:** Proje sahibi, Antigravity, Codex ve projeyi inceleyen geliştiriciler

> Bu belge ilk tasarımın ve işletme kararlarının onaylı v1.0 kaydı üzerine hazırlanmış 14.12.2026 tarihli v1.1 görsel güncellemesidir. Kullanıcı beyaz-mavi GymCore arayüzünü onayladı; önceki turuncu-siyah görsel kimlik bu kararla değiştirildi. Mimari, teknoloji, işlev kapsamı ve dört günlük Master Plan değişmemiştir.

## 1. Amaç, kullanıcı ve başarı ölçütü

GymCore AI, spor salonu çalışanının üyeleri kaydetmesini, paket satmasını/yenilemesini, ödemeleri izlemesini, geçerli üyelikle giriş-çıkışı yönetmesini ve işletmenin durumunu görmesini sağlayan Windows masaüstü uygulamasıdır. Gemini, toplu işletme verilerinden Türkçe ve eyleme dönük öneriler üretir. GymCore adı Gym (spor salonu) ve Core (çekirdek) birleşimidir.

Başarı: PostgreSQL üzerinde gerçek ve kalıcı verilerle çalışan, DevExpress tabanlı, OOP kavramları açıklanabilir, hata durumlarında kullanıcıyı yönlendiren ve başka bir geliştiricinin sürdürebileceği bir ürün. Öğrenci geliştirmeyi denetler, kodu açıklayabilir ve kullandığı AI yardımını raporda belirtir.

### 1.1 Onaylanmış kararlar

| Karar | Seçim |
|---|---|
| Ürün | GymCore AI |
| Mimari | Clean Architecture + Modular Monolith |
| Veritabanı | PostgreSQL |
| Veri erişimi | Entity Framework Core |
| AI sağlayıcısı | Gemini API |
| Görsel kimlik | Açık beyaz-mavi GymCore arayüzü (14.12.2026 tarihli kullanıcı onayı) |
| Navigasyon | Modern Sidebar Dashboard |
| Dil | Türkçe + localization altyapısı |
| Kapsam | Professional Core + kontrollü bonuslar |
| AI işlevi | AI Business Analyst |

### 1.2 Sınırlar ve önerilen varsayımlar (bu belge ile onaya sunulur)

- Tek salon, tek Windows masaüstü uygulaması, tek operatörlü ilk sürüm. PostgreSQL yerel çalışır; ilk sürüm ağ üzerinden çok terminalli çalışma iddiasında bulunmaz. Uygulama içi login/rol yönetimi yok; Windows oturumu ve sınırlı yetkili DB hesabı kullanılır. Üretim ortamına doğrudan dağıtım hedeflenmez.
- Üyelik paketleri gün cinsinden süreli ve TRY fiyatlıdır. Kısmi ödeme mümkündür; fazla ödeme, iade, indirim, dondurma, otomatik tahsilat yok. Üyelikler çakışmaz; gelecek tarihli yenileme mümkündür.
- Giriş/çıkış elle seçilen üye üzerinden yapılır; fiziksel turnike, QR, biyometri yok. Sağlık verileri toplanmaz.
- Kapsam dışı: mobil/web istemcisi, çok şube, e-fatura, abonelik ödeme sağlayıcısı, antrenman/beslenme planı, çoklu dil ekranı, CRM, microservices.
- Kabul edilemez: sahte AI cevabını gerçek gibi gösterme, sabit dashboard sayıları, yalnızca standart WinForms arayüzü, tüm mantığın forma yazılması, gerçek kişisel verilerin repoya veya Gemini'ye aktarılması, tek seferlik son gün commit'i, test edilmemiş sürüme tamamlandı deme.
- Bonus sırası: Excel dışa aktarma, basit rapor, belgelenmiş yedekleme/geri yükleme. Core tamamlanmadan bonus yok; son gün özellik ekleme yok.

## 2. Proje föyüne izlenebilirlik

Kaynak: `Donem_Projesi_Foyu(1).pdf`, s. 1–4. Föyün §2.5 ve rubriğinde AI zorunlu, §5'te opsiyonel olarak geçmektedir; güvenli yorum olarak zorunlu kabul edilir.

| Föy gereksinimi | Tasarım karşılığı | Kabul kanıtı |
|---|---|---|
| Visual Studio 2026, C#, Windows Forms | Windows hedefli Presentation | VS'de derleme ve çalışan uygulama |
| DevExpress zorunlu | GridControl, XtraForm, AccordionControl, editörler, ChartControl | Ekran görüntüleri ve demo |
| Access dışında DB, ilişkili tablolar, CRUD | PostgreSQL + EF Core, 5 tablo | Migration, CRUD ve DB entegrasyon testi |
| OOP | Domain sınıfları, kapsülleme, interface, polymorphism, koleksiyonlar, hata yönetimi | UML, testler ve teknik anlatım |
| GitHub | Süreç boyunca anlamlı commit, README, erişim | Gerçek commit geçmişi, repo bağlantısı |
| AI | Gerçek Gemini çağrısı | Başarılı canlı çağrı ve hata senaryosu |
| Rapor ve demo | Tasarım, ekranlar, test ve kullanım belgeleri | Rapor, sunum ve demo |

Rubrik: İşlevsellik 25, OOP 20, veritabanı 15, DevExpress 10, GitHub 10, rapor 10, demo 10; AI +10. Bu puanlar hedef kriterleridir, garanti değildir. Föyde istenen rapor bölümleri: kapak; amaç/özet; teknolojiler; ER; sınıf/mimari ve OOP; ekranlar; zorluklar/çözümler; sonuç, repo ve kaynaklar. Konunun en fazla 3 öğrenci tarafından seçilebildiğini öğrenci ayrıca doğrular.

## 3. Mimari yaklaşım ve gerekçesi

| Alternatif | Avantaj | Maliyet / karar |
|---|---|---|
| N-Tier | Daha az ilk kurulum | Veri erişimi ve iş kuralları daha kolay birbirine bağlanabilir; seçilmedi |
| Clean Architecture | Bağımlılıklar içe doğru; iş kuralları bağımsız | Birkaç proje ve sözleşme gerekir |
| Clean Architecture + Modular Monolith | Clean Architecture avantajları + işlevlere göre düzenli sınırlar, tek dağıtım | Onaylanan seçenek. Modüller mantıksal klasörler, ayrı servis veya ayrı DB değil |

Dört günlük süre için CQRS altyapısı, MediatR, event bus, generic repository katmanı ve ayrı mikroservisler zorunlu değil; sırf kalıp göstermek için eklenmez. Her modül yalnızca ihtiyaç duyduğu sözleşmeye bağımlı olur. Tek DbContext ile tutarlı yerel işlemler kullanılır.

### 3.1 Bağımlılık diyagramı (derleme zamanı)

```mermaid
flowchart TB
    P[GymCore.Presentation<br/>WinForms + DevExpress]
    A[GymCore.Application<br/>Use cases, DTOs, ports]
    D[GymCore.Domain<br/>Entities, rules, enums]
    I[GymCore.Infrastructure<br/>EF Core, HTTP adapters]
    P --> A
    A --> D
    I --> A
    I --> D
    P -. Composition root only .-> I
    I -. Runtime .-> DB[(PostgreSQL)]
    I -. HTTPS .-> G[Gemini API]
```

Domain dış projeye bağımlı değildir. Application EF Core/DevExpress bilmez. Infrastructure Application portlarını uygular. Presentation yalnızca `Program.cs`/bootstrap bölümünde Infrastructure DI kayıtlarını çağırır; formlar DbContext veya HTTP servisine doğrudan erişmez. Runtime akışı UI → Application → port → Infrastructure → DB/API → DTO → UI'dır.

### 3.2 Modül ve solution yapısı (önerilen dosya sözleşmesi)

```text
GymCore.sln
Directory.Build.props             # nullable, ortak derleme ayarları
Directory.Packages.props          # doğrulanan NuGet sürümleri
src/
  GymCore.Domain/
    Members/Member.cs
    Memberships/MembershipPlan.cs, Membership.cs
    Payments/Payment.cs
    Attendance/CheckIn.cs
    Common/DomainException.cs
  GymCore.Application/
    Abstractions/                  # repository/query ports, IUnitOfWork, IBusinessAnalyst
    Members/                      # MemberService, DTOs
    Memberships/                  # PlanService, MembershipService, DTOs
    Payments/PaymentService.cs
    Attendance/AttendanceService.cs
    Dashboard/DashboardService.cs
    Analytics/BusinessAnalysisService.cs
  GymCore.Infrastructure/
    Persistence/GymCoreDbContext.cs
    Persistence/Configurations/   # Fluent API, FK, index, constraints
    Persistence/Repositories/
    Persistence/Migrations/
    Persistence/DesignTimeDbContextFactory.cs
    AI/GeminiBusinessAnalyst.cs
    DependencyInjection.cs
  GymCore.Presentation/
    Program.cs, MainForm.cs
    Modules/{Dashboard,Members,Plans,Memberships,Payments,Attendance,Analytics}/
    Common/                       # messages, validation, shared UI helpers
    Resources/                    # tr-TR UI strings / future localization
    Theme/                        # skin, palette, sizing
    appsettings.example.json
tests/                           # root-level
  GymCore.UnitTests/
  GymCore.IntegrationTests/
docs/superpowers/specs/           # approved design
docs/superpowers/plans/           # later implementation plan
docs/adr/                        # important decision records
README.md
AGENTS.md                         # later agent handoff instructions
.gitignore
.editorconfig
```

`tests/` ve `docs/` solution kökünde yer alır. WinForms Designer tarafından yönetilen `.Designer.cs` ve `.resx` dosyaları normal şekilde saklanır. Paket/DB/AI ayarları ayrı; form başına kısa ömürlü işlem scope'u veya use-case başına DbContext; singleton DbContext yok. Tek işlemde değişmesi gereken kayıtlar aynı context/transaction ile kaydedilir. Asenkron servisler cancellation token kabul eder; UI thread bloke edilmez. İhtiyaç dışı soyutlama yapılmaz.

## 4. Teknik referans (önerilen, ortamda doğrulanacak)

| Bileşen | Seçim ve rol |
|---|---|
| IDE | Visual Studio 2026, .NET desktop development workload |
| .NET | .NET 10 LTS; core `net10.0`, UI `net10.0-windows` |
| UI | DevExpress WinForms, .NET 10 destekli lisanslı veya geçerli deneme sürümü (25.2+ uygun sürüm doğrulanır) |
| DB | PostgreSQL 17.x veya 18.x destekli güncel yama; önerilen 18.x, yerelde zaten 17 varsa onu koru |
| DB aracı | pgAdmin 4 veya psql; sunucu kurulumu native Windows, Docker zorunlu değil |
| ORM | EF Core 10.x + Npgsql.EntityFrameworkCore.PostgreSQL 10.x; `Microsoft.EntityFrameworkCore.Design`, `dotnet-ef` aynı ana sürüm |
| DI / config / log | Microsoft.Extensions.DependencyInjection, Configuration, Logging; minimal gerekli paketler |
| AI | Gemini Developer API, typed HttpClient; kararlı erişilebilir Flash sınıfı model yapılandırılabilir; kesin model kimliği gerçek API testi ile sabitlenir |
| Test | xUnit, gerçek PostgreSQL test veritabanı; HTTP test double |
| Source control | Git, GitHub, anlamlı commit, feature branch gerektiğinde |
| Tasarım | Mermaid + Markdown, Visual Studio Designer |

İlk ortam kontrolünde exact SDK/DevExpress/NuGet/DB sürümlerini kaydet ve restore/build doğrula. Sürüm uyumsuzluğu varsa kullanıcıya bildir; habersiz stack değiştirme. DevExpress feed anahtarı ve lisans dosyası repoya girmez. Föydeki 30 günlük deneme süresi ve filigran uyarısı teslim ortamında kontrol edilir. .NET ve DevExpress resmi belgeleri uyumluluğu destekler; yerel kurulum veya lisans bu belgeyle doğrulanmış değildir.

## 5. Fonksiyonel kapsam ve kabul ölçütleri

| ID | Modül | Zorunlu davranış |
|---|---|---|
| FR-01 | Üyeler | Ekle, listele, ara, düzenle, pasifleştir; ilişkisi olmayan üye silinebilir, geçmişi olan korunur |
| FR-02 | Paketler | Ekle, listele, düzenle, pasifleştir; hiç kullanılmamış paket silinebilir; eski üyelik fiyatı/süresi değişmez |
| FR-03 | Üyelikler | Aktif üyeye aktif paketle satış, plan süresine göre bitiş, çakışmasız yenileme, listeleme ve iptal kuralları |
| FR-04 | Ödemeler | Üyeliğe tam/kısmi tahsilat kaydet, geçmiş ve kalan borç göster; pozitif tutar ve borç sınırı |
| FR-05 | Giriş-çıkış | Aktif üye + o gün geçerli üyelik ile giriş; aynı üyeye açık ikinci ziyaret yok; açık ziyareti kapat |
| FR-06 | Dashboard | Gerçek DB'den KPI, gelir grafiği, son kayıtlar, bitişi yaklaşan üyeler |
| FR-07 | AI | Toplu KPI üzerinden gerçek Gemini analizi; Türkçe öneri, yükleniyor/iptal/hata durumları |
| FR-08 | Kullanılabilirlik | Arama, filtre, doğrulama, anlaşılır Türkçe hata, ortak tema ve navigasyon |

Bonus: Excel export (önce), rapor ve yedekleme (sonra); core ve AI yeşil olmadan yapılmaz. Kimlik doğrulama/rol ilk sürümde yoktur. Tüm modüllerin silme işlevine sahip olması gerekmez; finans ve ziyaret geçmişi korunurken üye/paket CRUD föyü karşılar.

## 6. PostgreSQL veri modeli

### 6.1 ER diyagramı

```mermaid
erDiagram
    MEMBERS ||--o{ MEMBERSHIPS : owns
    MEMBERSHIP_PLANS ||--o{ MEMBERSHIPS : defines
    MEMBERSHIPS ||--o{ PAYMENTS : receives
    MEMBERSHIPS ||--o{ CHECK_INS : authorizes
    MEMBERS {
        bigint id PK
        varchar full_name
        varchar phone
        varchar email
        boolean is_active
        timestamptz created_at
    }
    MEMBERSHIP_PLANS {
        bigint id PK
        varchar name
        int duration_days
        numeric price
        boolean is_active
        timestamptz created_at
    }
    MEMBERSHIPS {
        bigint id PK
        bigint member_id FK
        bigint plan_id FK
        varchar plan_name_snapshot
        date start_date
        date end_date_exclusive
        numeric agreed_price
        timestamptz cancelled_at
        timestamptz created_at
    }
    PAYMENTS {
        bigint id PK
        bigint membership_id FK
        numeric amount
        varchar method
        timestamptz paid_at
    }
    CHECK_INS {
        bigint id PK
        bigint membership_id FK
        timestamptz check_in_at
        timestamptz check_out_at
    }
```

CheckIns üyeyi üyelik FK'sı üzerinden tanır; member_id tekrar saklanmaz. Aynı üyenin farklı üyeliklerle eşzamanlı açık ziyareti olmasını işlem kilidi engeller (aşağıda).

### 6.2 Veri sözlüğü ve kısıtlar

Tüm `id` alanları bigint identity PK; belirtilmeyen alanlar NOT NULL. Metinler trim edilir. Türkçe adlar korunur. Timestamp alanları UTC `timestamptz`; üyelik takvim tarihleri PostgreSQL `date` / C# `DateOnly`. Salon takvimi Europe/Istanbul (Windows eşleniği Turkey Standard Time); tarih hesaplamaları test edilebilir saat hizmetinden alınır. Para `numeric(12,2)` / C# `decimal`; TRY; float kullanılmaz. Fiyat ve tutarlar iki ondalıktan fazla girilemez.

| Tablo | Alan ve türler | Kısıtlar |
|---|---|---|
| members | full_name varchar(120), phone varchar(30) NULL, email varchar(254) NULL, is_active bool, created_at timestamptz | full_name boş değil; telefon/e-posta ikisi de opsiyonel; doluysa format kontrolü |
| membership_plans | name varchar(80), duration_days int, price numeric(12,2), is_active bool, created_at | trim edilmiş name boş değil ve case-insensitive unique; 1–3650 gün, price >= 0 |
| memberships | member_id, plan_id, plan_name_snapshot varchar(80), start_date date, end_date_exclusive date, agreed_price numeric(12,2), cancelled_at timestamptz NULL, created_at | FK RESTRICT; end > start; agreed_price >= 0; çakışma önleme; plan adı, fiyat ve tarih satış anında sabit |
| payments | membership_id, amount numeric(12,2), method varchar(20), paid_at timestamptz | FK RESTRICT; amount > 0; method in Cash, Card, BankTransfer; gerçek kart verisi yok |
| check_ins | membership_id, check_in_at timestamptz, check_out_at timestamptz NULL | FK RESTRICT; çıkış >= giriş; membership_id üzerinde açık kayıtlar için partial unique index |

İndeksler: tüm FK'lar, memberships(member_id,start_date,end_date_exclusive), memberships(end_date_exclusive), payments(paid_at), check_ins(check_in_at); plan adı için `lower(name)` unique index. İlave indeks yalnız ölçüm/ihtiyaç ile. FK silme davranışı Restrict/NoAction; otomatik geçmiş silme yok. Veritabanı şeması EF Core migration'larıyla versiyonlanır; `EnsureCreated` ile migration karıştırılmaz.

### 6.3 İşlem tutarlılığı ve concurrency

İlk sürüm tek operatör olsa da yazma use-case'leri transaction kullanır. Aynı üye üzerinde üyelik oluşturma/yenileme/iptal, ödeme ve ziyaret yazmaları, üye pasifleştirme, gerekiyorsa silme işlemi ilgili `members` satırını PostgreSQL `FOR UPDATE` ile aynı transaction içinde kilitleyip kuralları tekrar kontrol eder. Application bunun için işlem kapsamı/lock portu tanımlar; SQL Infrastructure'da kalır. Paket satışı/paket düzenleme sırasında ilgili plan satırını kilitleyip aktiflik ve snapshot fiyatı tutarlı alınır; üye ve paket kilitleri gerekiyorsa hep üye → paket sırası. Çift tıklamada UI butonu kapanır. DB kısıtları ek savunmadır; çakışmasız üyelik ve borç toplamı kuralları kilit altındaki servis sorgusuyla korunur. DB'ye dışarıdan doğrudan iş verisi yazmak desteklenmez. İki ayrı connection ile yarış durumları entegrasyon testinde doğrulanır. İleride çok terminalli kullanım için yetkilendirme, concurrency ve DB düzeyinde ek kısıtlar yeniden değerlendirilir.

### 6.4 Kurulum ve veri güvenliği

Yerel `gymcore` veritabanı, ayrı `gymcore_test` DB; günlük çalışma için superuser olmayan kullanıcı. Migration'lar için yalnız gerekli DDL yetkili kurulum hesabı/işlemi; çalışma hesabına gerekli CRUD yetkileri verilir. `ConnectionStrings__GymCore`, ayrı test connection string ve `GEMINI_API_KEY` yerel ortam değişkenleri; `GEMINI_MODEL` konfigürasyondan. Örnek config yalnız placeholder içerir. Uygulama başlangıcında DB erişim hatası anlamlı mesaj verir; gizli değerleri göstermez. Açıkça işaretlenmiş sentetik demo verileri; gerçek müşteri verisi kullanılmaz. Test veya seed işlemi üretim DB'sini silmez. PostgreSQL dışa açık dinleme/port yönlendirme bu sürüm için gerekmez. Yedekleme bonusu için pg_dump/pg_restore adımları ve ayrı DB üzerinde geri yükleme testi.

## 7. İş kuralları (normatif öneriler)

1. Üye aktifliği ile üyelik geçerliliği ayrı kavramlardır. Aktif üyelik, iptal edilmemiş ve `start_date <= salonBugunu < end_date_exclusive` olan kayıttır. Gelecek, aktif, süresi dolmuş ve iptal durumları hesaplanır; zamanla değişen durum ayrı DB kolonu değildir.
2. Yeni üyelik başlangıcı bugün veya ileri tarih; `end_date_exclusive = start_date + duration_days`. Örn. 11.12.2026 + 30 gün = 10.01.2027 exclusive; kullanıcıya son geçerli gün 09.01.2027 gösterilir. Tarih aralıkları çakışamaz; mevcut iptal edilmemiş bir üyeliğin bitiş gününde yeni üyelik başlayabilir. Yenileme önerisi = max(bugün, son iptal edilmemiş üyeliğin exclusive bitişi).
3. Aktif olmayan üyeye yeni üyelik satılmaz, giriş verilmez. Geçmişi olan üyeyi silme yerine pasifleştir. Açık ziyareti olan üye önce çıkış yapar; pasifleştirme üyelik/borç geçmişini iptal etmez. Pasifleştirilmiş üyeler aktif üye KPI'sından hariçtir.
4. Satışta paket aktif olmalı. Paket fiyat/süre/adı sonraki düzenlemelerden etkilenmez. Paket arşivlenince eski üyelikler geçerliliğini korur.
5. İptal yalnız hiç ödeme ve ziyaret kaydı bulunmayan, henüz başlamamış üyelik için mümkündür. Başlamış veya kullanılmış üyelik iptali ve iade kapsam dışı. Kaydı fiziksel silme yok.
6. Borç = agreed_price − ödemeler toplamı. Ödeme yalnız iptal edilmemiş üyeliğe; üyelik bitmiş olsa da borç tahsil edilebilir. Kısmi ödeme var; negatif, sıfır, fazla ödeme yok. 0 fiyatlı üyelik için ödeme gerekmez. Ödeme silme/düzenleme ilk sürümde yok; gerçek finansal iade/düzeltme ileri sürüm.
7. Giriş için aktif üye + geçerli üyelik gerekir; borç tek başına giriş engeli değildir (önerilen işletme politikası). Aynı üyede bir açık ziyaret; çıkış, üyelik sonradan bitse de yapılabilir. Çıkış üye tarafından elle seçilir; geriye tarihli işlem yok.
8. Bir hata oluştuğunda yarım kayıt bırakma; bilinen iş kuralı hatası Türkçe gösterilir, teknik hata güvenli loga gider. Silme için onay; Grid yenileme yalnız başarılı commit sonrasında.

## 8. UML ve işlemlerin akışı

### 8.1 Domain + Application sınıf modeli (tasarım seviyesi)

```mermaid
classDiagram
    class Member {
        +long Id
        +string FullName
        +bool IsActive
        +UpdateContact()
        +Deactivate()
    }
    class MembershipPlan {
        +long Id
        +int DurationDays
        +decimal Price
        +Update()
        +Deactivate()
    }
    class Membership {
        +long MemberId
        +long PlanId
        +DateOnly StartDate
        +DateOnly EndDateExclusive
        +decimal AgreedPrice
        +IsValidOn(date) bool
        +Cancel()
    }
    class Payment {
        +long MembershipId
        +decimal Amount
        +PaymentMethod Method
    }
    class CheckIn {
        +long MembershipId
        +DateTimeOffset CheckInAt
        +DateTimeOffset CheckOutAt
        +Close(time)
    }
    class IBusinessAnalyst {
        <<interface>>
        +AnalyzeAsync(metrics, cancellationToken)
    }
    class GeminiBusinessAnalyst
    class BusinessAnalysisService
    class IMembershipRepository {
        <<interface>>
        +FindOverlapsAsync()
        +AddAsync()
    }
    class EfMembershipRepository
    class MembershipService
    Member "1" -- "0..*" Membership
    MembershipPlan "1" -- "0..*" Membership
    Membership "1" -- "0..*" Payment
    Membership "1" -- "0..*" CheckIn
    IBusinessAnalyst <|.. GeminiBusinessAnalyst
    BusinessAnalysisService ..> IBusinessAnalyst
    IMembershipRepository <|.. EfMembershipRepository
    MembershipService ..> IMembershipRepository
```

CheckOutAt nullable'dır. Entity setter'ları kontrollü; basit tek entity kuralları entity/factory method'larında, birden çok kayda ihtiyaç duyan kurallar Application use case'lerinde yürür. UML örnek imzaları nihai C# sözdizimi değil; DTO ve method imzaları Writing-plans sırasında kesinleşir. Interfaces + alternatif test implementasyonları runtime çok biçimliliğini gösterir; kalıtım yalnız gerçek gereksinim varsa kullanılır, yapay base sınıf yok. `List<T>`, read-only koleksiyonlar, LINQ, enum, domain exception ve try/catch föydeki OOP kapsamını görünür yapar.

### 8.2 Kullanım senaryoları

```mermaid
flowchart LR
    O((Salon çalışanı)) --> M[Üye yönet]
    O --> P[Paket yönet]
    O --> S[Üyelik sat / yenile]
    O --> T[Ödeme kaydet]
    O --> C[Giriş / çıkış]
    O --> D[Dashboard]
    O --> A[AI işletme analizi]
    S --> V[Geçerlilik ve çakışma kontrolü]
    T --> B[Borç kontrolü]
    C --> V2[Üyelik ve açık ziyaret kontrolü]
    A --> G[Gemini: toplu veri]
```

### 8.3 Ödeme sequence diyagramı

```mermaid
sequenceDiagram
    actor O as Operatör
    participant UI as PaymentView
    participant S as PaymentService
    participant R as Persistence ports
    participant DB as PostgreSQL
    O->>UI: Üyelik ve tutar seç
    UI->>S: RecordPaymentAsync(request)
    S->>R: Begin transaction + member lock
    R->>DB: Lock and read membership/payments
    DB-->>R: Membership and balance data
    R-->>S: Current state
    alt geçerli ödeme
        S->>R: Add payment + commit
        R->>DB: INSERT / COMMIT
        DB-->>R: Success
        R-->>S: Saved
        S-->>UI: Updated balance DTO
        UI-->>O: Başarılı, listeyi yenile
    else geçersiz tutar / iptal
        S->>R: Rollback
        S-->>UI: Türkçe iş kuralı hatası
    end
```

DB/connection exception durumunda rollback/dispose, güvenli log ve kullanıcıya tekrar deneyebileceği hata mesajı. Benzer transaction düzeni üyelik ve giriş-çıkış use-case'lerine uygulanır.

## 9. UI/UX tasarım sistemi

Beyaz-mavi GymCore: çalışma zemini `#F3F6FB`, sidebar/kart `#FFFFFF`, vurgu `#3478F6`, hover `#2465DA`, birincil metin `#17243A`, ikincil metin `#687991`, başarı `#16856B`, hata `#CC4251`, sınır `#DCE5F0`. Seçili menü ve satırlarda açık mavi zemin, beyaz yazılı mavi birincil düğmeler kullanılır. Segoe UI, 8 px spacing grid; kontroller klavye ile erişilebilir; tooltip/label, focus, DPI ve 1280×720 minimum hedef, 1440×900 tasarım referansı. DevExpress Office2019White skin ve palette kurulu sürümde doğrulanır.

```text
┌─────────────────────────────────────────────────────────────────────┐
│ GymCore AI       Genel Bakış                           11.12.2026  │
├──────────────────┬──────────────────────────────────────────────────┤
│ GENEL            │ Yönetim Paneli                                   │
│ ▸ Dashboard      │ [Aktif üye] [7 günde bitiş] [Aylık tahsilat]      │
│                  │ [Bugün giriş]                                    │
│ YÖNETİM          │ ┌──────────────────────┬───────────────────────┐ │
│ Üyeler           │ │ Son 6 ay tahsilat    │ Üyelik durumları      │ │
│ Paketler         │ │      grafik          │       grafik          │ │
│ Üyelikler        │ └──────────────────────┴───────────────────────┘ │
│ Ödemeler         │ ┌──────────────────────────────────────────────┐ │
│ Giriş / Çıkış    │ │ Bitişi yaklaşan üyelikler · GridControl      │ │
│                  │ └──────────────────────────────────────────────┘ │
│ ANALİZ           │                                                  │
│ AI Asistan       │ Durum: PostgreSQL bağlı                          │
└──────────────────┴──────────────────────────────────────────────────┘
```

### 9.1 Ekran sözleşmeleri

| Ekran | İçerik ve eylemler | DevExpress |
|---|---|---|
| MainForm | Sidebar, başlık, içerik host, bağlantı durumu | XtraForm, AccordionControl, PanelControl |
| Dashboard | 4 KPI, grafikler, yaklaşan bitişler | LabelControl, ChartControl, GridControl |
| Üyeler | Ara, filtrele, yeni/düzenle/sil/pasifleştir, detay | GridControl/GridView, SearchControl, XtraForm, TextEdit |
| Paketler | Paket listesi, süre/fiyat editörü | GridControl, SpinEdit, TextEdit |
| Üyelikler | Üye/paket seç, tarih, ücret, yenile/iptal | LookUpEdit, DateEdit, GridControl |
| Ödemeler | Üyelik seç, bakiye, tutar/yöntem, ödeme geçmişi | LookUpEdit, SpinEdit, GridControl |
| Giriş/Çıkış | Üye seç/ara, geçerlilik durumu, giriş/çıkış butonu, ziyaret geçmişi | SearchLookUpEdit, SimpleButton, GridControl |
| AI Asistan | Tarih aralığı, KPI önizleme, analiz üret, iptal, sonuç | DateEdit, SimpleButton, MemoEdit/label panels |

Tüm metinler Türkçe kaynak dizeleri (`.resx` veya eşdeğer merkezi localization). Kod ve DB adları İngilizce. `tr-TR` tarih/para görünümü; sayısal input kültür uyumlu; yeni dil eklemek için iş mantığını değiştirmek gerekmez. Her ekran loading/empty/error/success durumunu tanımlar; uzun sorgu veya AI çağrısı UI'yı kilitlemez. Mümkünse edit dialog'ları aynı layout, zorunlu alan işareti, kaydet/iptal buton düzeni ile oluşturulur. Grid'e entity yerine DTO bağlanır; UI'dan kontrolsüz DB güncellemesi yok.

## 10. Dashboard ve AI Business Analyst

### 10.1 KPI tanımları

- Aktif üye: `is_active=true` ve bugün en az bir geçerli üyelik bulunan benzersiz üyeler.
- 7 günde bitecek: bugün geçerli, aktif üyeye ait, son geçerli günü bugün ile bugün+6 arasında olan üyelikler.
- Aylık tahsilat: salon yerel takvimindeki mevcut ayın ödeme `paid_at` toplamı (gelir muhasebesi değil, tahsilat).
- Bugünkü giriş: salon yerel günündeki check-in kayıtlarının sayısı; aynı üyenin ayrı ziyaretleri ayrı sayılır.
- Gelir grafiği: mevcut ay dahil son 6 takvim ayı tahsilat toplamı; boş ay 0. Üyelik durum grafiği: iptal/gelecek/aktif/süresi dolmuş, tüm kayıtlar (üyenin pasif olması üyelik zaman durumunu değiştirmez); etiketler bu farkı açıklar.
- Yenilenecek liste: 7 günlük bitiş filtresi; yerel tarih ve son geçerli gün. Dashboard verisi gerçek DB sorgularından; işlem sonrası refresh.

### 10.2 Entegrasyon

```mermaid
flowchart LR
    UI[AI Asistan] --> S[BusinessAnalysisService]
    S --> Q[Aggregate query port]
    Q --> DB[(PostgreSQL)]
    S --> V[Allowlisted metrics DTO]
    V --> I[IBusinessAnalyst]
    I --> H[GeminiBusinessAnalyst / HttpClient]
    H --> G[Gemini Developer API]
    G --> H --> R[Validate response]
    R --> UI
```

- Kullanıcı seçilen tarih aralığında analiz ister (varsayılan son 30 yerel takvim günü, en fazla 365 gün). Gönderilecek alanlar: tarih aralığı, bugünkü aktif üye sayısı, 7 gün içinde bitecek üyelik sayısı, seçilen aralık toplam tahsilatı ve ziyaret sayısı, seçilen aralık yeni üyelik sayısı, bugün iptal edilmemiş üyeliklerin toplam kalan borcu. Her alanın zaman kapsamı DTO'da açık. Tahsilat/borç TRY, yeni üyelik sayısı `created_at` üzerinden.
- Veriler uygulamada hesaplanır; AI DB'ye bağlanmaz, SQL üretip çalıştırmaz, kayıt değiştirmez. Ad, e-posta, telefon, ID, üye notu, sağlık bilgisi, anahtar veya connection string gönderilmez.
- Sabit talimat: Türkçe özet, en fazla 3 bulgu ve 3 öneri; yalnız verilen sayılara dayan, olmayan veri icat etme, tahminleri öneri diye işaretle. Yanıt önerilen JSON alanları `summary`, `findings[]`, `recommendations[]`, `limitations`; erişilen modelde desteklenen yapılandırılmış çıktı şeması veya güvenli metin ayrıştırma doğrulanır. Geçersiz, boş veya aşırı uzun cevap gösterilmez; UI düz metin render eder. Model çıktısı karar değil öneridir.
- Gemini Developer API: resmi REST belgesindeki desteklenen stateless metin çağrısı; model/endpoint config. Google güncel dokümanı Interactions API'yi yeni geliştirmeler için öneriyor, generateContent da destekleniyor; önerilen adapter ilk bağlantı testinde Interactions API ile doğrulanır, farklı API gerekiyorsa gerekçe kaydedilir. Model adı uydurulmaz; gerçek erişim testi. `x-goog-api-key` ve TLS; anahtar loga girmez. API key masaüstünde son kullanıcıya karşı tam korunamaz; yalnız lokal demo anahtarı. Gerçek ürün dağıtımında sunucu proxy gerekir.
- 30 sn timeout, kullanıcı iptali, en fazla bir geçici hata retry (429/5xx ve makul Retry-After; iptal/401/403/400 için yok). Boş veri halinde dış çağrı olmadan veri yetersiz mesajı. İnternet/API hatasında CRUD ve dashboard çalışır; sahte AI sonucu gösterilmez. Analiz sonuçları ilk sürümde kalıcı değil. API kullanım maliyeti/kota kullanıcı hesabına bağlıdır.

## 11. Test, güvenlik ve kabul kapıları

| Test ID | Kritik senaryo | Beklenen |
|---|---|---|
| T01 | Temiz DB, migration, CRUD, yeniden açma | Şema oluşur, veriler kalır |
| T02 | Boş ad / geçersiz iletişim / negatif fiyat | Kayıt yok, Türkçe hata |
| T03 | İlişkisiz üye/paket silme; geçmişli üye/paket silme | İlki başarılı, ikincisi reddedilir/pasifleştirme sunulur |
| T04 | Üyelik ilk/son gün, exclusive bitiş; çakışan yenileme | Tarih kuralları doğru; çakışma reddedilir |
| T05 | Paket fiyat değişimi | Eski üyeliğin fiyatı, adı ve tarihi korunur |
| T06 | Kısmi ödeme, tam ödeme, fazla/sıfır/negatif ödeme | Bakiye doğru; geçersiz işlemler reddedilir |
| T07 | Aynı üyeye eşzamanlı üyelik/ödeme işlemi | Çakışma/fazla tahsilat oluşmaz |
| T08 | Süresi biten/pasif üye girişi; iki açık ziyaret; çıkış | Kurallar doğru; bitmiş üyeliğin açık ziyareti kapanır |
| T09 | Boş dashboard, ay/gün sınırı ve test verisi | KPI ve grafikler doğru, boş durumda 0 |
| T10 | Gemini gerçek çağrı, timeout, 401/429, bozuk JSON, iptal | Gerçek Türkçe analiz veya anlamlı hata; uygulama donmaz |
| T11 | AI payload ve log kontrolü | PII/secret yok |
| T12 | 1280×720, DPI, klavye, Türkçe karakterler | Ekranlar erişilebilir, taşma yok |
| T13 | Fresh clone / restore / build / test / demo | README ile başka ortamda kurulum mümkün (lisans ve DB önkoşulları belirtilmiş) |

Domain unit testleri tarihler ve tek entity davranışları; Application unit testleri port doubles; gerçek PostgreSQL entegrasyon testleri FK/migrations/transactions/concurrency (EF InMemory bunların yerine geçmez). Gemini HTTP doubles hata durumlarını sınar; gerçek çağrı ayrı smoke test. UI manuel testler zorunlu; otomatik UI framework eklenmesi gerekmez. Global UI exception handler son savunmadır, beklenen hatalar use-case seviyesinde ele alınır. Test sonucu/komut çıktısı belgelenir; hata çözülmeden başarı iddiası yok.

## 12. Dört günlük sınır ve geliştirme organizasyonu (henüz ayrıntılı plan değil)

| Gün | Odak | Çıkış kapısı |
|---|---|---|
| 11 Aralık | Onaylı tasarım ve çevre doğrulama; bu akşamın sınırlı süresi dikkate alınır | DB, DevExpress ve Gemini erişimi için doğrulama; mümkünse ilk derlenebilir altyapı |
| 12 Aralık | Uçtan uca üyeler/paketler/üyelik/ödeme/ziyaret | Gerçek PostgreSQL ile temel senaryo ve kritik testler |
| 13 Aralık | UI tamamlama, dashboard ve gerçek Gemini | Core özellikleri tamamlanmış; bonuslar yalnız kapı geçilirse |
| 14 Aralık | Feature freeze, test, düzeltme, rapor, sunum, demo | Temiz kurulum, test kanıtı, erişilebilir repo, rapor, sunum |

AI destekli 4 günlük teslim hedefi koşulludur: kurulum/lisans/API erişimi, öğrencinin çalışma saatleri ve doğrulama kapasitesi belirleyicidir. Bugünkü akşam süresi sınırlıdır; ilk gün eksik kalan altyapı ikinci gün öncelik olur, bonuslar kesilir. Temel işlev, AI ve DevExpress şartları kesilmez.

Antigravity ana geliştirme; Codex bağımsız review/test/ayrı dosya kapsamlı görevler. Aynı dosyada aynı anda çalışılmaz; plan ve git durumu önce okunur. Öğrenci anlamlı değişiklikleri inceler, çalıştırır ve commit eder; uydurma commit veya test geçmişi yok. Gereksiz paket, kapsam genişletme veya tasarım değişimi onaysız yapılmaz. AGENTS.md, task ID, dosya yolu, TDD/test komutu ve commit adımları onay sonrası Writing-plans çıktısında yazılır.

## 13. Tasarım incelemesi ve onay

**Builder check:** Bu belge bağımsız alt ajan bulunmadığından geliştirici gözüyle aynı asistan tarafından iç tutarlılık açısından gözden geçirildi; bağımsız kod incelemesi, çalışma zamanı testi veya şema uygulaması yapılmadı. Kontrol noktaları: FK ilişkileri ile iş kuralları, exclusive tarih, parasal hassasiyet, DI bağımlılıkları, gerçek AI erişimi, dört günlük scope ve teslim kriterleri. Kesin paket yamaları, yerel PostgreSQL/DevExpress kurulumu ve model erişimi geliştirme ortamı kontrolüne bırakıldı. Repo ve komut yolları öneridir.

**Onaylanması gereken yeni tasarım kararları:** tek salon/operatör ve login olmaması; TRY ve kısmi ödeme; borçlu fakat geçerli üyeliğin giriş yapabilmesi; gün bazlı üyelik ve exclusive bitiş; yalnız başlamamış, ödemesiz ve ziyaretsiz üyeliğin iptal edilebilmesi; CheckIns'in membership FK üzerinden bağlanması; yalnız sentetik veri ile demo; bonusların core sonrası yapılması. Bunlar bu belgedeki mimari ve iş kurallarının parçasıdır, kullanıcı tarafından daha önce tek tek onaylanmamıştır.

**Writing-plans geçişi:** Tasarım 11.12.2026 tarihinde onaylandıktan sonra Master Plan hazırlandı; kullanıcı daha sonra günlük görev hiyerarşisini dört ana görev ve 16 alt göreve çevirmeyi istedi. Yerel Writing-plans skill mevcut ve kullanıldı; tasarım kapsamı değiştirilmedi.

## 14. Kaynaklar

- Ders: `Donem_Projesi_Foyu(1).pdf`, s. 1–4 (teknik gereksinimler, OOP, teslim ve rubrik).
- `brainstorming.pdf` ve `brainstorming(1).pdf`, s. 1–5 (aynı skill; özellikle yaklaşım seçimi, written design, approval gate).
- Microsoft .NET sürümleri: https://learn.microsoft.com/en-us/dotnet/core/releases-and-support
- EF Core 10: https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew
- DevExpress WinForms uyumluluk: https://docs.devexpress.com/WindowsForms/401191/dotnet-core-support
- DevExpress trial: https://www.devexpress.com/products/try
- Npgsql EF Core 10: https://www.npgsql.org/efcore/release-notes/10.0.html
- PostgreSQL destek politikası: https://www.postgresql.org/support/versioning/
- Gemini Developer API: https://ai.google.dev/gemini-api/docs
- Gemini API geçiş: https://ai.google.dev/gemini-api/docs/migrate-to-interactions

**Belge sonu — onay bekleniyor.**

## Mevcut görsel kaynak kararı — 22.12.2026 eşitleme kaydı

14.12 tarihli beyaz-mavi kararın ardından kullanıcı mor Ironpulse referansını istedi. Güncel yerel kaynaklar açık gri `#F5F6FA`, beyaz yüzey ve mor `#604AE1` paletini uygular. Bu ek önceki beyaz-mavi renk tablosunu güncel görsel kaynak açısından tamamlar. Clean Architecture, Windows masaüstü DevExpress WinForms, PostgreSQL/EF Core ve Gemini korunur. Görsel kaynakların yayımlanması güncel canlı UI/DPI kabulü veya DevExpress dağıtım yetkisi anlamına gelmez.
