# GymCore AI Proje Raporu

**Durum:** Final teslim değerlendirmesi. Uygulama release’i henüz yayımlanmamıştır.
**Tarih:** 21.12.2026
**Ders:** YMH219 — Nesne Tabanlı Programlama
**Öğrenci bilgisi:** Ad ve numara, kullanıcının açık GitHub yayımlama talimatıyla final PDF kapağında yer almaktadır.
**Final PDF:** [GymCore_AI_Final_Raporu_2026-12-21.pdf](GymCore_AI_Final_Raporu_2026-12-21.pdf)
**Uygulama PDF hizmeti:** Toplu DB metrikleriyle test edildi; WinForms UI eylemi DevExpress lisans kapısı nedeniyle bağlı değil.

## 1. Giriş

### 1.1. Projenin tanıtılması

GymCore AI, tek şubeli bir spor salonunun üye ve paket kayıtlarını, üyelik satışlarını, tahsilatları, borç durumunu, manuel giriş-çıkışları ve işletme istatistiklerini yöneten Windows masaüstü uygulamasıdır. Dashboard verileri PostgreSQL’den hesaplanır. Gemini Business Analyst yalnızca onaylanan toplu ölçülerle çalışır.

### 1.2. Amaç

Proje C# nesne tabanlı programlama kavramlarını gerçek bir masaüstü iş akışında göstermeyi amaçlar. Domain kuralları arayüzden ayrılır. İlişkisel bütünlük ve geçmiş koruması PostgreSQL’de uygulanır. Operatör güncel salon durumunu ve toplu işletme ölçülerini görüntüler.

### 1.3. Kapsam

İlk sürüm tek şube ve tek operatör içindir. Uygulama içi login/rol, turnike, çoklu şube, mobil/web istemcisi, iade ve otomatik tahsilat kapsam dışıdır. Kısmi ödeme ve borç desteklenir. Üyeliği geçerli borçlu üye giriş yapabilir. Üyelik aralıkları çakışmaz ve geçmiş korunur.

### 1.4. Teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil ve çalışma zamanı | C# ve .NET 10 |
| Arayüz | Windows Forms, DevExpress WinForms 26.1.7 |
| Veritabanı | PostgreSQL 18.7, UTF-8, ICU tr-TR |
| Veri erişimi | EF Core 10.0.16, Npgsql provider 10.0.4 |
| Yapay zekâ | Gemini Developer API, `gemini-3.5-flash-lite` varsayılanı |
| Test | xUnit 2.9.3 |
| Sürüm kontrolü | GitHub, Conventional Commits |

## 2. Proje planı

### 2.1. Kullanıcılar

Sistemin birincil kullanıcısı Windows oturumuyla çalışan spor salonu operatörüdür. Üyeler uygulamaya doğrudan giriş yapmaz. İlk sürümde uygulama içi kullanıcı ve rol tablosu bulunmaz.

### 2.2. Gantt iş akışı

```mermaid
gantt
    title Dört günlük Master Plan
    dateFormat YYYY-MM-DD
    axisFormat %d.%m
    section T01 Foundation
    T01.1 Ortam ve risk kapısı        :a1, 2026-12-11, 1d
    T01.2 Gemini bağlantı denemesi    :a2, 2026-12-11, 1d
    T01.3 Solution ve Domain          :a3, 2026-12-11, 1d
    T01.4 PostgreSQL şema ve migration:a4, 2026-12-11, 1d
    section T02 Core Development
    T02.1 Portlar, kalıcılık ve DI    :b1, 2026-12-12, 1d
    T02.2 Üye ve paket CRUD           :b2, 2026-12-12, 1d
    T02.3 Üyelik satışı ve yenileme   :b3, 2026-12-12, 1d
    T02.4 Ödeme ve borç               :b4, 2026-12-12, 1d
    T02.5 Giriş ve çıkış              :b5, 2026-12-12, 1d
    section T03 UI and AI
    T03.1 Uygulama kabuğu             :c1, 2026-12-13, 1d
    T03.2 Dashboard                   :c2, 2026-12-13, 1d
    T03.3 Gemini Business Analyst     :c3, 2026-12-13, 1d
    T03.4 Demo ve entegrasyon kapısı  :c4, 2026-12-13, 1d
    section T04 Quality and Release
    T04.1 Regresyon ve güvenlik       :d1, 2026-12-14, 1d
    T04.2 README, rapor ve demo       :d2, 2026-12-14, 1d
    T04.3 Release ve handoff          :d3, 2026-12-14, 1d
```

Master Plan’daki 16 alt görevin iş sırası korunmuştur. Son release kabul kapısı lisans ve UI/kurulum kontrolleri nedeniyle açık kalmıştır.

### 2.3. İşlevsel ihtiyaçlar

| ID | Modül | Kabul davranışı | Final kanıtı |
|---|---|---|---|
| FR-01 | Üyeler | Ekle, ara, düzenle, listele, pasifleştir ve geçmişi koru | PostgreSQL servis testleri geçti, son UI testi bekliyor |
| FR-02 | Paketler | CRUD, arşivleme ve geçmiş satış fiyatını koru | PostgreSQL servis testleri geçti, son UI testi bekliyor |
| FR-03 | Üyelik | Satış, çakışmasız yenileme ve koşullu iptal | PostgreSQL servis testleri geçti, son UI testi bekliyor |
| FR-04 | Ödeme | Kısmi/tam tahsilat ve borç hesabı | PostgreSQL servis testleri geçti, son UI testi bekliyor |
| FR-05 | Giriş-çıkış | Geçerli üyelikte giriş ve açık ziyareti kapatma | PostgreSQL servis testleri geçti, son UI testi bekliyor |
| FR-06 | Dashboard | Gerçek veritabanı göstergeleri ve grafikler | Birim ve sorgu testleri geçti |
| FR-07 | AI | Toplu metrikle gerçek Gemini analizi | Sentetik ölçülerle API adapter testi geçti |
| FR-08 | Kullanılabilirlik | Arama, doğrulama, Türkçe durum ve navigasyon | Kaynak incelemesi var, son canlı UI doğrulaması bekliyor |

### 2.4. İşlevsel olmayan ihtiyaçlar

İlişkisel bütünlük, işlemsel yazma, test/üretim veritabanı ayrımı, hassas bilgileri kaydetmeme, kullanıcıya anlaşılır Türkçe durum, izinli AI veri kapsamı ve katman sınırları uygulanmıştır. Yük testi yapılmamıştır.

### 2.5. UML diyagramları

#### Class

```mermaid
classDiagram
    class Member {
      +long Id
      +string FullName
      +bool IsActive
      +UpdateContact(fullName, phone, email)
      +Deactivate()
    }
    class MembershipPlan {
      +string Name
      +int DurationDays
      +decimal Price
      +Update(name, durationDays, price)
      +Deactivate()
    }
    class Membership {
      +long MemberId
      +long PlanId
      +DateOnly StartDate
      +DateOnly EndDateExclusive
      +decimal AgreedPrice
      +IsValidOn(date)
      +Overlaps(start, end)
      +Cancel(now)
    }
    class Payment {
      +long MembershipId
      +decimal Amount
      +PaymentMethod Method
      +DateTimeOffset PaidAt
    }
    class CheckIn {
      +long MembershipId
      +DateTimeOffset CheckInAt
      +DateTimeOffset CheckOutAt
      +Close(now)
    }
    class BusinessAnalysisService
    class IBusinessAnalyst {
      <<interface>>
      +AnalyzeAsync(metrics, ct)
    }
    class GeminiBusinessAnalyst
    Member "1" --> "0..*" Membership : member history
    MembershipPlan "1" --> "0..*" Membership : sales
    Membership "1" --> "0..*" Payment : payment history
    Membership "1" --> "0..*" CheckIn : visit history
    BusinessAnalysisService --> IBusinessAnalyst : uses port
    IBusinessAnalyst <|.. GeminiBusinessAnalyst : implemented by
```

#### Activity

```mermaid
flowchart TD
    A([Operatör üye seçer]) --> B{Üye aktif mi?}
    B -- Hayır --> X[Türkçe uyarı ve iptal]
    B -- Evet --> C{Paket aktif ve tarih uygun mu?}
    C -- Hayır --> X
    C -- Evet --> D{Üyelik aralığı çakışıyor mu?}
    D -- Evet --> X
    D -- Hayır --> E[Transaction içinde üyeliği snapshot ile kaydet]
    E --> F[Ödeme gir ve borcu yeniden hesapla]
    F --> G([Listeyi yenile])
```

#### Use Case

```mermaid
flowchart LR
    O[Operatör]
    subgraph G[GymCore AI]
      M((Üye yönetimi))
      P((Paket yönetimi))
      S((Üyelik satışı / yenileme))
      Y((Ödeme ve borç takibi))
      A((Giriş / çıkış kaydı))
      D((Dashboard ve AI analizi))
    end
    O --- M
    O --- P
    O --- S
    O --- Y
    O --- A
    O --- D
```

#### Sequence

```mermaid
sequenceDiagram
    actor O as Operatör
    participant V as DevExpress Form
    participant S as Application Service
    participant R as Infrastructure Repository
    participant DB as PostgreSQL
    O->>V: Form eylemi
    V->>S: DTO + CancellationToken
    S->>S: Doğrulama ve iş kuralı
    S->>R: Port çağrısı ve transaction
    R->>DB: EF Core sorgu/yazma
    DB-->>R: Sonuç
    R-->>S: Entity veya projection
    S-->>V: DTO
    V-->>O: Türkçe durum ve güncel liste
```

#### Interaction

```mermaid
flowchart LR
    O[1 Operatör] -->|2 tıklama| V[3 Form olayı]
    V -->|4 async use case| S[5 Application Service]
    S -->|6 port / unit of work| R[7 Repository]
    R -->|8 SQL| DB[(9 PostgreSQL)]
    DB -->|10 satır sonucu| R
    R -->|11 DTO eşlemesi| S
    S -->|12 sonuç| V
    V -->|13 yenileme| O
```

### ER

![GymCore AI ER diyagramı](../design/ER-DIAGRAM.png)

Şema `members`, `membership_plans`, `memberships`, `payments` ve `check_ins` tablolarından oluşur. Üyelik paket adı ve fiyatı satış anında snapshot olarak saklanır. Ödeme ve ziyaret geçmişi korunur. Foreign key davranışı geçmiş kayıtları koruyacak biçimdedir. Üyelik aralıkları exclusive end kullanır. Bakiyeler tahsilat toplamından hesaplanır.

## 3. Proje gerçekleştirilmesi

### 3.1. Mimari

Clean Architecture ve Modular Monolith kullanılır. Presentation DevExpress WinForms ekranlarını ve composition root’u içerir. Application use-case servislerini, DTO’ları ve portları tanımlar. Domain entity’leri ve iş kurallarını saklar. Infrastructure EF Core/Npgsql ve Gemini adaptörlerini sağlar. Formlar doğrudan SQL veya DbContext kullanmaz.

### 3.2. Modüller ve ekran görüntüleri

Depodaki ekran görüntüleri gerçek uygulamadan 13.12.2026 tarihinde alınmıştır. Bunlar sonradan yapılan açık gri/mor arayüz yenilemesinden önceki koyu Sport Black & Orange görünümüdür. Güncel arayüzün ekran akışları ve 1280×720, %125 DPI birleşimi bu final görevde doğrulanmamıştır.

- [Dashboard](../screenshots/t03-normal-dashboard.jpg)
- [Üyeler](../screenshots/t03-normal-members.jpg)
- [Paketler](../screenshots/t03-normal-plans.jpg)
- [Üyelikler](../screenshots/t03-normal-memberships.jpg)
- [Ödemeler](../screenshots/t03-normal-payments.jpg)
- [Giriş ve çıkış](../screenshots/t03-normal-attendance.jpg)
- [Gemini AI](../screenshots/t03-normal-gemini.jpg)

#### Form açıklamaları

- **Dashboard:** Üye, geçerli üyelik, tahsilat ve ziyaret gibi işletme göstergelerini, yaklaşan yenilemeleri ve modüllere geçişi sunar.
- **Üye yönetimi:** Üyeleri tablo halinde listeler, ad/iletişim bilgisine göre arar ve durum filtresi sağlar; ekleme, düzenleme ve pasifleştirme akışlarını başlatır. İlişkili geçmiş veri katmanı kurallarıyla korunur.
- **Paket yönetimi:** Üyelik planlarını ad, süre ve ücretle yönetir. Satış anındaki plan adı ve fiyatı üyelik kaydında snapshot olarak saklanır.
- **Üyelik yönetimi:** Satış, yenileme ve koşullu iptal işlemlerini sağlar; aktif, başlayacak, süresi dolmuş ve iptal edilmiş üyelikleri filtreler. Tarih çakışması ve iptal şartları servis/domain kurallarıyla denetlenir.
- **Ödemeler:** Üyelik, tutar ve yönteme göre kısmi/tam tahsilat kaydeder; ödeme geçmişi ile kalan bakiyeyi gösterir. Borç tahsilat toplamından hesaplanır.
- **Giriş/çıkış:** Üye seçimi, geçerli üyelik kontrolü, giriş kaydı, açık ziyareti kapatma ve tüm/açık/tamamlanmış ziyaret filtrelerini sağlar. Üyelik geçerliyse borç tek başına girişi engellemez.
- **Gemini AI analizi:** Tarih aralığı ve operatöre gösterilen toplu metrik önizlemesini kullanır, analizi başlatma/iptal etme ve sonucu gösterme akışlarını sağlar. Gerçek ad, telefon ve e-posta Gemini’ye gönderilmez.

Görseller ve açıklamalar 13.12.2026 tarihli eski tema sürümünü anlatır; güncel açık gri/mor UI kanıtı değildir.

### 3.3. Test ve kalite

| Kontrol | Sonuç | Sınır |
|---|---|---|
| Release birim testleri | 61 geçti, 0 başarısız, 0 atlandı | WinForms form davranışını ölçmez |
| PostgreSQL entegrasyon testleri | 49 geçti, 0 başarısız, 0 atlandı | Yalnız `gymcore_test`; uygulama UI’si değil |
| PDF rapor hizmeti | 4 birim + 1 PostgreSQL entegrasyon testi geçti; gerçek `gymcore` salt-okunur smoke PDF üretti | UI düğmesi/SaveFileDialog bağlı değil |
| Gemini canlı API | Sentetik ölçülerle gerçek API adapter çağrısı başarılı, 10.655 ms | UI üzerinden çağrı değil; yanıt metni loglanmadı |
| NuGet zafiyet taraması | Bilinen açık bulunmadı | Restore edilmiş paketler |
| Kaynak değişiklikleri whitespace | `git diff --check` temiz | Git satır sonu uyarıları sürer |
| Final Release çözüm derlemesi | Çalıştırılmadı | DevExpress trial koşulu |
| Son uygulama UI testi | Yapılmadı | Güncel DevExpress dağıtım lisansı yok |

Önceki T04 kaydında Release derlemesi 0 hata ve DX1000 uyarısıyla tamamlanmıştı. Bu kayıt sonradan değişen kodun güncel Release derlemesi değildir.

## 4. Öngörülen eksiklikler

### 4.1. Planlanan fakat tamamlanmayan işler

- 1280×720 ve %125 DPI birleşiminde son dashboard kontrolü yapılmadı.
- Güncel form klavye sırası ve son tasarım akışları canlı uygulamada yeniden test edilmedi.
- Application/Infrastructure PDF rapor hizmeti toplu metriklerden çıktı üretiyor; WinForms UI eylemi ve son kullanıcı akışı henüz bağlı değil.
- Setup.exe oluşturulmadı ve kurulumu test edilmedi.
- Güncel kaynak için son Release çözüm derlemesi yapılmadı.
- GitHub v1.0.0 tag’i ve Release’i oluşturulmadı.
Rapor PDF'si kullanıcının önceki açık yayımlama talimatıyla GitHub'a yüklendi; bu rapor, ürün içi PDF arayüz akışının yerine geçmez.

### 4.2. İleride değerlendirilebilecek modüller

Login/roller, turnike, çok şube, iade, otomatik tahsilat ve web/mobil istemci ilk sürüm kapsamı dışındadır. Bunlar mevcut teslimde eklenmemiştir.

## 5. Proje teslimi ve kurulum

Setup.exe bulunmadığı için gerçek kurulum akışı veya kurulum ekran görüntüsü yoktur. DevExpress WinForms trial/Evaluation kullanım koşulları uygulama oluşturma ve DevExpress dosyalarını dağıtma izni sağlamıyor. Dağıtım dokümanı da DevExpress kullanan uygulama için geçerli lisans istiyor. Bu nedenle paketleme, temiz kurulum ve final release adımları engelli durumdadır ([WinForms Controls EULA](https://www.devexpress.com/support/eulas/winforms-controls.xml), [redistribution and deployment](https://docs.devexpress.com/WindowsForms/15031/build-an-application/redistribution-and-deployment)).

### 5.1. Lisans engelini çözme seçenekleri

1. **Üniversite/bölüm koltuğu:** Bölümde önceden lisanslı WinForms geliştirici koltuğu varsa bu kullanıcıya yazılı ve koşullara uygun atanabilir. Böyle bir ücretsiz koltuk doğrulanmadı.
2. **DevExpress ücretsiz hakkı:** Ürün ücretsizse EULA §1.3 ile kullanılabilir; güncel DevExpress ücretsiz ürün listesinde WinForms yok. Ayrı ücretsiz WinForms hakkı doğrulanmadı.
3. **Trial geçmişi:** Trial/Evaluation altında uygulama veya proje oluşturma yasak; trial dosyaları dağıtılamaz. Trial geçmişi için yazılı izin yok.
4. **Ücretli abonelik:** Kullanıcı talimatı gereği satın alınmayacak; çözüm olarak kullanılmayacak.

DX1000 trial koşuluyla uygulama dağıtımı başlatılmayacaktır. PDF rapor hizmeti QuestPDF 2026.9.2 Community License ile ayrıca lisanslandı; bu DevExpress WinForms için hak sağlamaz. Lisans anahtarı veya NuGet kimlik bilgisi repo/Setup.exe içine konmamalıdır.

Setup aracı için WiX Toolset v6 Burn ücretsiz araç adayıdır: resmi proje, bakım ücretini gelir elde eden kullanım için şart koşar ve Burn tek `.exe` paket oluşturabilir. GymCore için WiX paketi oluşturulmadı veya test edilmedi; DevExpress hakları çözülmeden lisanssız uygulama dosyalarını paketlemeyeceğiz.

Yetkili lisans ve mevcut projenin kullanımı için gerekli yazılı teyit sağlandıktan sonra şu adımların tamamı yeniden doğrulanmalıdır.

1. Geçerli DevExpress lisansıyla güncel Release derlemesi
2. PostgreSQL yerel bağlantı yapılandırması ve migration kontrolü
3. Setup.exe üretimi
4. Kurulumun ayrı bir test ortamında çalıştırılması
5. Her formun işlevsel testi, AI akışı ve 1280×720/%125 DPI kontrolü
6. Gerçek kurulum ekran görüntüleri ve v1.0.0 GitHub Release

Parola, bağlantı dizesi, DevExpress lisans dosyası ve Gemini API anahtarı GitHub’a konmamalıdır.

## 6. Sonuç

GymCore AI’nin veri modeli, katmanlı mimarisi ve ana iş kuralları 61 birim ve 49 PostgreSQL entegrasyon testiyle doğrulanmıştır. QuestPDF rapor hizmeti gerçek `gymcore` DB'den salt-okunur toplu metrik alarak PDF üretmiş; Gemini altyapı adaptörü sentetik verilerle gerçek çağrı yapıp yanıt şemasını çözmüştür.

Proje final release olarak kapanmamıştır. Uygulama PDF hizmetinin WinForms düğmesi/SaveFileDialog bağlantısı, Setup.exe, temiz kurulum, güncel UI senaryoları, 1280×720/%125 DPI kontrolü ve v1.0.0 yayını tamamlanmamıştır. DX1000 trial koşulu devam ettiği sürece uygulama build/dağıtımı yapılamaz. Hangi maddelerin geçtiği ve hangilerinin engelli olduğu raporda açıkça ayrılmıştır.

Kod ve test senaryosu geliştirme sürecinde OpenAI Codex/ChatGPT’den yardım alınmıştır. Öğrenci çözümü incelemeli, anlamalı ve teknik sunumda açıklamalıdır.

## 7. Kaynaklar

1. Fırat Üniversitesi, **NTP-Rapor Dosyası.pdf**, rapor bölümleri ve teslim formatı.
2. Fırat Üniversitesi, **Dönem Projesi Föyü.pdf**, teknik şartlar ve değerlendirme ölçütleri.
3. GymCore AI, [onaylı tasarım](../superpowers/specs/2026-12-11-gymcore-ai-design.md) ve [Master Plan](../superpowers/plans/2026-12-11-gymcore-ai-master-plan.md).
4. GymCore AI, [ER diyagramı](../design/ER-DIAGRAM.md) ve [test sonuçları](../verification/TEST-RESULTS.md).
5. DevExpress, [WinForms Controls EULA](https://www.devexpress.com/support/eulas/winforms-controls.xml).
6. DevExpress, [WinForms redistribution and deployment](https://docs.devexpress.com/WindowsForms/15031/build-an-application/redistribution-and-deployment).
7. DevExpress, [WinForms subscription](https://www.devexpress.com/Products/NET/Controls/WinForms/).
8. DevExpress, [lisans anahtarı ve DX1000 açıklaması](https://docs.devexpress.com/GeneralInformation/405494/trial-register/set-up-your-dev-express-license-key).
9. DevExpress, [güncel ücretsiz ürünler](https://www.devexpress.com/Products/Try/).
10. QuestPDF, [Community lisansı](https://www.questpdf.com/license/configuration.html) ve [NuGet 2026.9.2/.NET 10](https://www.nuget.org/packages/QuestPDF/2026.9.2).
11. WiX Toolset, [v6 bakım ücreti](https://github.com/wixtoolset/wix) ve [Burn bundle/Setup.exe](https://docs.firegiant.com/wix/).
12. Google AI, [Gemini API belgeleri](https://ai.google.dev/gemini-api/docs).
13. Microsoft, [Entity Framework Core belgeleri](https://learn.microsoft.com/ef/core/).
14. PostgreSQL, [resmî belgeler](https://www.postgresql.org/docs/).
15. GymCore AI, [GitHub repository](https://github.com/Halit1elnehsen/GymCore-AI).
