# GymCore AI Proje Raporu

**Durum:** Son teslim denetimi. Uygulama release’i henüz yayımlanmamıştır.
**Temel rapor tarihi:** 22.12.2026 · **Son ek/revizyon:** 27.12.2026
**Ders:** YMH219 — Nesne Tabanlı Programlama
**Öğrenci bilgisi:** Ad ve numara, kullanıcının açık GitHub yayımlama talimatıyla final PDF kapağında yer almaktadır.
**Final PDF:** [GymCore_AI_Final_Raporu_2026-12-22.pdf](GymCore_AI_Final_Raporu_2026-12-22.pdf)
**Gerçek çıktı örneği:** [PostgreSQL toplu metrik PDF’si](examples/GymCore_Toplu_Isletme_Raporu_2026-12-22.pdf), 22.12.2026 tarihli 30 günlük salt-okunur veri kesiti.
**Uygulama PDF hizmeti:** Application/Infrastructure hizmeti gerçek PostgreSQL verisinden PDF üretiyor ve örnek çıktı eklendi; DevExpress WinForms düğmesi/SaveFileDialog yazılı ücretsiz lisans iznine kadar bağlı değil.

## Güncel takip — yalıtılmış demo hazırlığı, 27.12.2026

Kullanıcı DevExpress yetkisinin henüz olmadığını doğruladı ve bağımsız hazırlıkların sürmesini seçti. UI kaynakları değiştirilmedi, yeni uygulama ekran görüntüsü alınmadı. [UX/olay incelemesi](../verification/UX-WORKFLOW-AUDIT.md) bütün mevcut düğme gruplarının kaynak akışını ve açık sorunları kaydeder; canlı tıklama testi değildir.

Yeni `gymcore_demo`, UTF8/ICU tr-TR olarak ayrı oluşturuldu. 15 sentetik üye, 3 paket, 15 üyelik, 15 ödeme ve 13 ziyaret birbirine ID ile bağlıdır. Başlangıç ölçüleri: 11 aktif üye, 3 yaklaşan bitiş, aylık 18900 TRY, bugün 2 giriş. İlk kurulum transaction/tablo kilitleri ve demo şeması seed işaretiyle atomiktir. Tekrar/eşzamanlı seed çoğaltmaz; operatör düzenlemeleri korunur. Yeni iş tablosu veya üretim migration'ı yoktur.

Son kontrol: 74/74 birim ve yeni demo veritabanındaki ayrı test şemalarında 5/5 entegrasyon testi PASS. Testler aynı isimli iki sentetik kişiyi ID ile ayırır; kısmi ödeme, borçlu aktif kişinin giriş/çıkışı, paket snapshot'ı, ilişkili geçmiş silme engeli ve Dashboard yeni sorgu değerlerini doğrular. Gerçek `gymcore` ve `gymcore_test` iş tablolarının sayı/içerik hash'leri önce/sonra aynı kaldı. Önceki 49 test bu çalışmada tekrar koşulmadı.

Demo toplu verileriyle Gemini'den gerçek doğrulanmış yanıt 3104 ms'de alındı. [Demo PDF örneği](examples/GymCore_Demo_Toplu_Rapor_2026-12-27.pdf) gerçek `gymcore_demo` metriklerinden üretildi; bunlar UI içi AI/PDF akışının kabulü değildir. Final PDF'nin 31–32. sayfaları bu güncellemeyi ve gerçek demo PDF örneğini içerir. Önceki sayfa sayıları ve test koşuları tarihsel nüshalara aittir.

Yapılandırılmış gerçek veritabanında Ayham eşleşmesi bulunmadı; yanlış kişinin ilişkileri varsayılmadı veya değiştirilmedi. Seçili kişiden üyelik açma, açılır menü, pasiflik açıklamaları, global ekran yenileme, GUI demo kısayolu/banner, güncel ekran görüntüleri, tam Release/DPI ve Setup kabulü hâlâ açık. **Demo Hazirlik** masaüstü kısayolu yalnız komut aracıdır. [Ayrıntılı kanıt ve sınırlar](../verification/DEMO-PREPARATION.md).

## Kaynak sürümü eşitleme notu — 22.12.2026

Güncel kaynak hedefi açık gri-mor Windows masaüstü arayüzüdür: `#F5F6FA` zemin, beyaz yüzey ve `#604AE1` vurgu. Yerelde bekleyen Presentation, Dashboard DTO ve PostgreSQL sorgu değişiklikleri birlikte incelendi. Dört KPI, haftalık ziyaret ve altı aylık tahsilat grafikleri, Gemini kartı, yenileme listesi, hızlı giriş, son dört ziyaret ve son 30 günlük yoğun saat göstergesi kaynakta mevcuttur. Yeni tablo veya migration eklenmedi.

Release test projeleri bu çalışma sırasında yeniden çalıştırıldı: 61/61 birim ve 49/49 PostgreSQL entegrasyon testi geçti; atlanan test yok. Bunlar WinForms arayüzünü derlemez veya görsel olarak doğrulamaz. Dashboard kapanışında aynı `CancellationTokenSource` iki ayrı noktadan dispose ediliyordu; yinelenen olay işleyicisi kaldırıldı, temizlik mevcut `Dispose(bool)` sahibinde bırakıldı. Bu düzeltmenin canlı uygulama kapanış testi yapılmadı.

Sol menü grupları hâlâ `Expanded = true`, `Enabled = false` ayarlıdır; kullanıcının açılır/kapanır menü isteği çözülmüş değildir. Güncel UI/klavye, 1280×720/%125 DPI ve uygulama içi PDF, Setup.exe, temiz kurulum, v1.0.0 kapıları açık kalır. Bu yayın yalnız projeye ait kaynakları ve belgeleri içerir; DevExpress DLL/EXE/NuGet paketleri, lisans dosyaları, özel feed ve yerel yapılandırma dağıtılmaz. Ayrıntılar: [kaynak inceleme kaydı](../verification/SOURCE-SYNC.md).

Eski T03 ekranları [tarihli arşive](../screenshots/archive/2026-12-13-black-orange/) taşındı. Final PDF'nin 30. sayfasındaki kaynak eşitleme eki bu son durumu kaydeder; önceki bölümlerdeki test/teslim kayıtlarının kapsamını genişletmez.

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
| PDF raporu | QuestPDF 2026.9.2 Community |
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

Önceki koyu Sport Black & Orange arayüzün ekran görüntüleri final PDF ve PowerPoint’ten çıkarıldı. Arşiv dosyaları `docs/screenshots/archive/2026-12-13-black-orange/` altında saklanır, ancak güncel arayüz kanıtı değildir. Açık gri/mor GymCore AI Windows masaüstü uygulamasının güncel gerçek görüntüleri DevExpress için yazılı proje yetkisi gelmediğinden alınmadı. HTML tasarımından veya üretilmiş görsellerden uygulama ekranı eklenmedi. Güncel ekran akışları ile 1280×720 ve %125 DPI birleşimi doğrulanmamıştır.

#### Form açıklamaları

- **Dashboard:** Aktif üye, bugünkü giriş, süresi yaklaşan üyelik ve aylık tahsilat KPI’larını; haftalık ziyaret/altı aylık tahsilat grafiğini, yenileme listesini, hızlı girişi ve son ziyaretleri sunar. Gemini kartındaki veritabanı özeti gerçek AI cevabı olarak sunulmaz; AI çağrısı kullanıcı eylemiyle başlar.
- **Üye yönetimi:** Üyeleri tablo halinde listeler, ad/iletişim bilgisine göre arar ve durum filtresi sağlar; ekleme, düzenleme ve pasifleştirme akışlarını başlatır. İlişkili geçmiş veri katmanı kurallarıyla korunur.
- **Paket yönetimi:** Üyelik planlarını ad, süre ve ücretle yönetir. Satış anındaki plan adı ve fiyatı üyelik kaydında snapshot olarak saklanır.
- **Üyelik yönetimi:** Satış, yenileme ve koşullu iptal işlemlerini sağlar; aktif, başlayacak, süresi dolmuş ve iptal edilmiş üyelikleri filtreler. Tarih çakışması ve iptal şartları servis/domain kurallarıyla denetlenir.
- **Ödemeler:** Üyelik, tutar ve yönteme göre kısmi/tam tahsilat kaydeder; ödeme geçmişi ile kalan bakiyeyi gösterir. Borç tahsilat toplamından hesaplanır.
- **Giriş/çıkış:** Üye seçimi, geçerli üyelik kontrolü, giriş kaydı, açık ziyareti kapatma ve tüm/açık/tamamlanmış ziyaret filtrelerini sağlar. Üyelik geçerliyse borç tek başına girişi engellemez.
- **Gemini AI analizi:** Tarih aralığı ve operatöre gösterilen toplu metrik önizlemesini kullanır, analizi başlatma/iptal etme ve sonucu gösterme akışlarını sağlar. Gerçek ad, telefon ve e-posta Gemini’ye gönderilmez.

Tüm güncel form ve modal ekran görüntüleri bu raporda eksiktir. Kaynak kod ve servis testleri form açıklamalarını destekler, ancak görsel kanıt yerine geçmez. Her forma ait güncel görüntü ve canlı form kontrolü yazılı DevExpress ücretsiz proje yetkisi sağlandıktan sonra yapılmalıdır.

| Form / pencere | Kaynak kod türü | Ekran kanıtı |
|---|---|---|
| `MainForm` | DevExpress `XtraForm` | Güncel gerçek görüntü alınmadı |
| `DashboardView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |
| `MemberView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |
| `MemberEditDialog` | DevExpress `XtraForm` | Güncel gerçek görüntü alınmadı |
| `PlanView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |
| `PlanEditDialog` | DevExpress `XtraForm` | Güncel gerçek görüntü alınmadı |
| `MembershipView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |
| `MembershipSaleDialog` | DevExpress `XtraForm` | Güncel gerçek görüntü alınmadı |
| `PaymentView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |
| `AttendanceView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |
| `AnalyticsView` | DevExpress `XtraUserControl` | Güncel gerçek görüntü alınmadı |

Yeni ekran görüntüsü üretmek için trial lisanslı WinForms uygulamasını açmadım. Bu rapor eski ekranları güncelmiş gibi sunmaz.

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

Önceki T04 kaydında Release derlemesi 0 hata ve DX1000 uyarısıyla tamamlanmıştı. Bu kayıt sonradan değişen kodun güncel Release derlemesi değildir. Birim ve entegrasyon test projeleri UI assembly’sini derlemez.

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

### 4.3. Karşılaşılan zorluklar ve çözümler

| Zorluk | Uygulanan çözüm | Son durum |
|---|---|---|
| PostgreSQL kümesi `C` locale ile başlatıldı; Windows bölge ayarını değiştirmek Türkçe sıralama için uygun değildi. | İşletim sistemi ayarları korunarak veritabanları UTF-8 ve ICU `tr-TR` ile oluşturuldu; EF Core/Npgsql ve Türkçe arama/sıralama testleri yapıldı. | Çözüldü |
| Üretim verisiyle test yapılması silme/değiştirme riski taşıyordu. | Entegrasyon fixture’ı `gymcore_test` dışında çalışmayı reddediyor. Gerçek PDF örneği PostgreSQL salt-okunur transaction içinde yalnız toplu metriklerle üretildi. | Çözüldü; üye/ödeme ayrıntısı dışarı çıkarılmadı |
| İlk Gemini modeli uygulama analizinde gecikme ve HTTP 503 verdi. | Gerçek model listesi ve `generateContent` desteği kontrol edildi; varsayılan `gemini-3.5-flash-lite` seçildi. Başarılı API denemeleri sentetik toplu ölçülerle kaydedildi. | Adapter düzeyinde çözüldü; güncel UI akışı tekrar doğrulanmadı |
| Birim ve entegrasyon derlemeleri aynı anda başlatıldığında ortak `obj` çıktısı kilitlendi. | Komutlar sırayla yeniden çalıştırıldı; 61 birim ve 49 PostgreSQL entegrasyon testi geçti. | Çözüldü |
| Ders föyü trial sürümünü tam işlevli ve 30 gün ücretsiz diye anlatırken güncel DevExpress EULA trial ile uygulama/proje oluşturmayı ve dağıtmayı yasaklıyor. | Ücretli satın alma yapılmadı; trial ile UI kodu/build/kurulum/screenshot işlemi durduruldu. Kullanıcı üniversite veya DevExpress’ten yazılı ücretsiz izin alacağını bildirdi. | Yazılı izin bekleniyor; UI/Setup kapısı açık |
| PDF üretim servisi testli olsa da kullanıcı arayüzünden çağrılamıyor. | Gerçek DB çıktısı backend service ile üretildi ve bu rapora örnek olarak eklendi. | Rapor dosyası hazır; UI düğmesi lisans iznine bağlı |
| Güncel form ekranları ve kurulum görüntüsü için uygulamanın tekrar çalıştırılması gerekiyor. | Eski ekranlar arşiv olarak işaretlendi; sahte ekran veya ölçüm kullanılmadı. | Güncel form görüntüleri, DPI testi ve kurulum izne kadar bekliyor |

## 5. Proje teslimi ve kurulum

Setup.exe bulunmadığı için gerçek kurulum akışı veya kurulum ekran görüntüsü yoktur. DevExpress WinForms trial/Evaluation kullanım koşulları uygulama oluşturma ve DevExpress dosyalarını dağıtma izni sağlamıyor. Dağıtım dokümanı da DevExpress kullanan uygulama için geçerli lisans istiyor. Bu nedenle paketleme, temiz kurulum ve final release adımları bekliyor ([WinForms Controls EULA](https://www.devexpress.com/support/eulas/winforms-controls.xml), [redistribution and deployment](https://docs.devexpress.com/WindowsForms/15031/build-an-application/redistribution-and-deployment)).

### 5.1. Lisans engelini çözme seçenekleri

1. **Üniversite/bölüm koltuğu:** Bölümde önceden lisanslı WinForms geliştirici koltuğu varsa bu kullanıcıya yazılı ve koşullara uygun atanabilir. Kullanıcı bu yolu araştırıyor; atama henüz doğrulanmadı.
2. **DevExpress ücretsiz hakkı:** Ürün ücretsizse EULA §1.3 ile kullanılabilir; güncel DevExpress ücretsiz ürün listesinde WinForms yok. Ayrı ücretsiz WinForms hakkı doğrulanmadı.
3. **Trial geçmişi:** Trial/Evaluation altında uygulama veya proje oluşturma yasak; trial dosyaları dağıtılamaz. Trial geçmişi için yazılı izin yok.
4. **Ücretli abonelik:** Kullanıcı talimatı gereği satın alınmayacak; çözüm olarak kullanılmayacak.

Güncel EULA’nın §1.2.1 tanımı, DevExpress kullanan kaynak kodu veya tasarım varlığını bir AI aracına oluşturan/değiştiren talimat veren kişiyi de geliştirici sayar. Bu nedenle yazılı ücretsiz yetki veya kullanıcıya atanmış uygun lisans doğrulanmadan DevExpress UI kaynaklarında, uygulama varlıklarında, tam build’de ya da dağıtım paketinde çalışma yapılmaz. Trial/Evaluation için §1.4 uygulama oluşturmayı ve trial dosyalarını dağıtmayı yasaklar; §6 dağıtım koşullarını düzenler.

DX1000 trial koşuluyla uygulama dağıtımı başlatılmayacaktır. PDF rapor hizmeti QuestPDF 2026.9.2 Community License ile ayrıca lisanslandı; bu DevExpress WinForms için hak sağlamaz. Lisans anahtarı veya NuGet kimlik bilgisi repo/Setup.exe içine konmamalıdır.

WiX Toolset v6 Burn, tek `.exe` bootstrapper üretebilen bir kurulum aracı adayıdır. Resmî proje bakım ücreti koşullarını belirtir; bu GymCore için lisans uygunluğunu veya DevExpress dağıtım hakkını tek başına çözmez. Paket oluşturulmadı veya test edilmedi. Yetkili DevExpress uygulama çıktısı olmadan sahte/eksik Setup.exe oluşturulmayacaktır.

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

Spor salonu yönetimi konusu, üye, üyelik, tahsilat ve giriş-çıkış gibi günlük işlemleri tek iş akışında ilişkilendirdiği ve ilişkisel veri modeli ile iş kurallarını somut biçimde gösterebildiği için seçilmiştir. Proje kapsamı, kullanıcının onayladığı tek şube/tek operatör işletme senaryosuna uygundur.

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

## Ek A. İlk dönem proje föyü uygunluk matrisi

| Föy maddesi | Kanıt | Son durum |
|---|---|---|
| Bireysel C# Windows Forms projesi; Visual Studio 2026 | C#/.NET 10 WinForms kaynakları ve mevcut Visual Studio ortamı | Kaynak mevcut; son UI/Release derlemesi yapılmadı |
| DevExpress arayüzü zorunlu | `MainForm`, modül görünümleri ve dialogs DevExpress `XtraForm`/`XtraUserControl` kullanıyor | Kaynak mevcut; yazılı ücretsiz lisans ve dağıtım izni bekleniyor |
| Access dışı veritabanı | PostgreSQL 18, EF Core/Npgsql; beş ilişkili iş tablosu | PASS; test DB ve gerçek DB salt-okunur PDF örneği doğrulandı |
| GitHub ve süreç içi commit geçmişi | Public `GymCore-AI`, `main`, README ve Conventional Commits | PASS; gizli bilgi taraması temiz |
| Yapay zekâ desteği zorunlu | Gemini Business Analyst adapter, sentetik metriklerle canlı API denemesi | Adapter kanıtı mevcut; güncel UI canlı testi bekliyor |
| Sınıf/nesne ve kapsülleme | `Member` factory, private setters, private validation/mutation | PASS; Ek C kod alıntıları |
| Kalıtım ve/veya polimorfizm | DevExpress form inheritance ve `IBusinessAnalyst` interface polymorphism | PASS; Ek C |
| Interface/abstract, generic collections, exceptions, layers | Application ports, `IReadOnlyList<T>`/`IReadOnlyDictionary<TKey,TValue>`, `DomainException`, Clean Architecture | PASS; Ek C |
| İlişkili tablolarda CRUD, doğrulama ve Türkçe hata | PostgreSQL integration tests, Domain/Application validation, `UiErrorPresenter` | Veri/servis testleri PASS; güncel form akışı tekrar doğrulanmadı |
| Rapor ve teslimler | Akademik rapor, gerçek metrik PDF örneği, sunum/demo dosyaları, GitHub | Rapor ve PDF örneği hazır; DevExpress UI/Setup kanıtları blocked |

Föy §2.2, trial kurulumunu tam işlevli ve 30 günlük değerlendirme seçeneği olarak anlatır. Güncel DevExpress WinForms EULA §1.4 ise trial altında uygulama/proje oluşturmayı, dağıtım maddeleri de trial dosyalarının dağıtımını yasaklar. Bu çatışmayı öğretim föyü vendor EULA’sının yerine geçiyormuş gibi yorumlamadık. Kullanıcı üniversite veya DevExpress’ten bu proje için ücretsiz yazılı izin alacağını bildirmiştir; izin henüz teslim edilmedi.

Rubrik için öğretim elemanı puanı tahmin edilmemiştir. İşlevsellik, OOP, DB, DevExpress, GitHub, rapor, sunum ve AI satırlarının kanıt/sınırı yukarıda ayrı gösterilmiştir.

## Ek B. Son rapor şablonu uygunluk matrisi

| NTP-Rapor Dosyası şablon maddesi | Rapordaki bölüm/kanıt | Son durum |
|---|---|---|
| Kapak, öğrenci, proje adı | Kapak sayfası | PASS |
| Önsöz ve teşekkür | Önsöz sayfası | PASS |
| 1.1 Tanıtım, 1.2 Amaç, 1.3 Kapsam, 1.4 Teknolojiler | Bölüm 1 | PASS |
| 2.1 Kullanıcılar | Bölüm 2.1 | PASS |
| 2.2 GANT/Gantt iş akışı | Gantt görseli | PASS |
| 2.3 İşlevsel ve 2.4 işlevsel olmayan ihtiyaçlar | Gereksinim tablosu | PASS |
| 2.5 Class, Activity, Use Case, Sequence, Interaction UML | Beş ayrı diyagram | PASS |
| 3.1 Her modül/form resmi ve açıklaması | Form envanteri ve açıklamalar; önceki tema görüntüleri final PDF’ye alınmadı | Kısmi; tüm güncel gerçek form görüntüleri eksik |
| 3.2 ER diyagramı | Beş tablo ve ilişkileri | PASS |
| 3.3 PDF çıktı/rapor | Gerçek aggregate PDF örneği ve sayfa görüntüsü | Backend output PASS; uygulama içi düğme/akış lisans iznine bağlı |
| 4.1 Planlanan eksikler, 4.2 zenginleştirme fikirleri | Bölüm 4 | PASS; açık maddeler saklanmadı |
| Zorluklar ve çözümler | Bölüm 4.3 | PASS; her madde için çözüm ve durum yazıldı |
| 5. Setup.exe ve adımların resimleri | Bölüm 5 | BLOCKED; paket ve gerçek kurulum görüntüsü yok |
| 6. Genel değerlendirme, artı/eksi, tercih sebebi, kişisel katkı | Bölüm 6 | PASS |
| 7. Kaynaklar | Bölüm 7 | PASS |

## Ek C. OOP kavramları gerçek kodda

Örnekler projedeki gerçek koddan alınmıştır. Kod blokları yalnız açıklamayı kısa tutmak için çevresindeki bağımlılıkları göstermeyen alıntılardır.

**Sınıf, nesne ve kapsülleme — `src/GymCore.Domain/Members/Member.cs`:**

```csharp
public string FullName { get; private set; } = string.Empty;

public static Member Create(string fullName, string? phone, string? email, DateTimeOffset now)
{
    ValidateFullName(fullName);
    var member = new Member { CreatedAt = now.ToUniversalTime(), IsActive = true };
    member.SetContact(fullName, phone, email);
    return member;
}

public void UpdateContact(string fullName, string? phone, string? email) =>
    SetContact(fullName, phone, email);
```

`Member` bir sınıftır; `Create` ile oluşan değer nesnedir. Property dışarıdan yalnız okunur. Değişiklik ve doğrulama `SetContact`/validation metotlarından geçer.

**Interface ve çalışma zamanı polimorfizmi — `IBusinessAnalyst`, `BusinessAnalysisService` ve `GeminiBusinessAnalyst`:**

```csharp
public interface IBusinessAnalyst
{
    Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct);
}

public sealed class GeminiBusinessAnalyst : IBusinessAnalyst
```

Yukarıdaki bildirimler gerçek kaynak satırlarıdır. `BusinessAnalysisService` yapıcısı `IBusinessAnalyst analyst` alır ve `return await analyst.AnalyzeAsync(metrics, ct);` ile interface portunu çağırır. DI, `GeminiBusinessAnalyst` uygulamasını bağlar. Domain veya Application Gemini HTTP sınıfına doğrudan bağlanmaz.

**Generic koleksiyonlar ve değişmez DTO — `BusinessAnalysisDtos.cs`:**

```csharp
public sealed record AnalysisResult(
    string Summary,
    IReadOnlyList<string> Findings,
    IReadOnlyList<string> Recommendations,
    string Limitations);
```

DTO bulgu ve öneri listelerini `IReadOnlyList<T>` üzerinden taşır. Ayrıca UI hata anahtarları `IReadOnlyDictionary<string, string>`/`Dictionary<string, string>` ile eşlenir.

**İstisna yönetimi — `Member.cs` ve `UiErrorPresenter.cs`:**

```csharp
catch (FormatException)
{
    throw new DomainException("member.email.invalid");
}
```

Domain kararlı bir hata anahtarı üretir; WinForms `UiErrorPresenter` içindeki `IReadOnlyDictionary<string, string>` eşlemesi bunu yerelleştirilmiş metne bağlar. Teknik ayrıntılar kullanıcıya stack trace olarak gösterilmez.

**Kalıtım:** `MainForm : XtraForm` ve `AnalyticsView : XtraUserControl, INavigationAware` DevExpress taban sınıflarını kullanır. Uygulama kendi Domain hiyerarşisini zorlamak yerine iş davranışındaki polimorfizm için portları tercih eder.

## Ek D. Gerçek PDF çıktı örneği

Örnek dosya: [GymCore_Toplu_Isletme_Raporu_2026-12-22.pdf](examples/GymCore_Toplu_Isletme_Raporu_2026-12-22.pdf). `gymcore` bağlantısı kontrol edildi; `SET TRANSACTION READ ONLY` ile başlatılmış Npgsql transaction içinde `GymReportService` çalıştırıldı. Tarih aralığı 22.11.2026–22.12.2026’dır. PDF strict parser ile bir sayfa olarak açıldı; başlık, dönem, KPI alanları ve Türkçe para karakterleri doğrulandı. E-posta, telefon, üye adı, ödeme satırı, parola, bağlantı dizesi ve Gemini anahtarı içermez.

![Gerçek PostgreSQL toplu metrik PDF çıktısı](examples/GymCore_Toplu_Isletme_Raporu_2026-12-22-preview.png)

Bu çıktı Application/Infrastructure rapor servisinden üretilmiştir. DevExpress WinForms arayüzünde PDF düğmesi henüz yoktur; bu nedenle çıktı NTP şablonundaki “uygulama içi PDF” maddesini tek başına tamamlanmış yapmaz.

## Ek E. Sunum ve canlı demo senaryosu

Sunum konuşmacı akışı ve zaman planı [SUNUM.md](SUNUM.md) içindedir. Gerçek UI demosu yalnız geçerli ücretsiz DevExpress izni, güncel Release build’i ve ayrı bir boş demo veritabanı hazır olduğunda yapılmalıdır. Mevcut kullanıcının `gymcore` veritabanı demo CRUD/test için kullanılmaz.

Canlı demo hedef akışı: 1) sentetik üye ekle; 2) paket seçip üyelik sat; 3) kısmi ödeme yap ve kalan borcu göster; 4) üyeliği geçerli borçlu üyeye giriş/çıkış kaydet; 5) dashboard’u yenile; 6) Gemini önizlemesinde yalnız toplu KPI’ları doğrula ve canlı analizi çalıştır; 7) rapor düğmesi izinli build’e eklendikten sonra PDF’yi kaydet, dönemi/KPI’ları kontrol et; 8) demo veritabanını gerçek `gymcore`’a dokunmadan temizle. API anahtarı gösterilmez. İzin veya build yoksa adımlar “canlı test yapıldı” diye anlatılmaz; yalnız otomatik test ve burada sunulan gerçek PDF örneği gösterilir.
