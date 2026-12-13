# GymCore AI Proje Raporu

**Ders:** Nesne Tabanlı Programlama
**Teslim:** Dönem projesi
**Öğrenci bilgisi:** Yerel teslim nüshasında bulunur; public depoya eklenmemiştir.

## 1. Özet ve amaç

GymCore AI, tek şubeli bir spor salonunun üye ve paket kayıtlarını, üyelik satışlarını, ödemelerini ve manuel giriş/çıkışlarını yönetmek için geliştirilmiş Windows masaüstü uygulamasıdır. PostgreSQL’den hesaplanan dashboard, aktif üye ve tahsilat durumunu gösterir. Gemini Business Analyst yalnızca açıkça izin verilen toplu ölçüleri analiz eder.

Projenin amacı; nesne tabanlı programlama ilkelerini, katmanlı mimariyi ve ilişkisel veritabanı kurallarını çalışan bir iş akışında göstermektir. Gerçek üye verisi kullanılmamıştır. Arayüz ve demo görüntülerindeki üye adları sentetiktir.

## 2. Kapsam ve işletme kuralları

İlk sürüm tek şube ve tek operatör için tasarlandı. Kullanıcı girişi ve rol yönetimi zorunlu tutulmadı. Üyelik tarihleri çakışmaz; satış anındaki paket adı ve fiyatı geçmiş kayıtta korunur. Ödemeler kısmi olabilir ve borç ödenmeden üyelik geçerliyse giriş yapılabilir. Gelecekte başlayacak, ödemesiz ve kullanılmamış üyelik iptal edilebilir; ödeme ve ziyaret geçmişi silinmez.

Turnike, çoklu şube, personel rolleri ve dışa aktarma gibi ek modüller ilk sürüm kapsamına alınmadı.

## 3. Kullanılan teknolojiler

| Alan | Kullanılan teknoloji |
| --- | --- |
| Dil ve çalışma zamanı | C# ve .NET 10, SDK 10.0.401 |
| Masaüstü arayüz | Windows Forms ve DevExpress WinForms 26.1.7 |
| Veri tabanı | PostgreSQL 18.7, UTF-8, ICU tr-TR |
| Veri erişimi | EF Core Design 10.0.16, Npgsql provider 10.0.4 |
| Yapay zekâ | Gemini Developer API, gemini-3.5-flash-lite varsayılanı |
| Test | xUnit 2.9.3, .NET Test SDK 17.14.1 |
| Sürüm kontrolü | Git, public GitHub deposu, Conventional Commits |

DevExpress bileşenleri doğrudan NuGet paketlerinden kullanıldı. T04 derlemesi DX1000 değerlendirme uyarısı verdi. Uyarı bir derleme hatası oluşturmadı fakat lisans uygunluğu ve dağıtım kapısını açık bıraktı. Bu nedenle proje v1.0.0 olarak yayımlanmadı. Güncel durum [ortam doğrulama kaydında](../verification/ENVIRONMENT.md) açıklanmıştır.

## 4. Katmanlı mimari

Presentation katmanı DevExpress XtraForm ve modül ekranlarını içerir. Application use case servislerini, DTO’ları ve interface portlarını tanımlar. Domain üye, paket, üyelik, ödeme ve ziyaret kurallarını altyapı bağımlılığı olmadan uygular. Infrastructure EF Core/Npgsql repository’lerini, migration’ları, istatistik sorgularını ve Gemini adaptörünü sağlar.

Presentation içindeki composition root bağımlılıkları kurar. Ekranlar her iş için kısa ömürlü servis scope’u kullanır. Domain ve Application, DevExpress’e bağlı değildir. Domain’de gereksiz kalıtım kullanılmadı; değiştirilebilir saat, repository ve analist bağımlılıkları interface tabanlı polimorfizmle verilir.

### Sınıf ilişkileri

~~~mermaid
classDiagram
    Member "1" --> "0..*" Membership : üyelik geçmişi
    MembershipPlan "1" --> "0..*" Membership : satış snapshotı
    Membership "1" --> "0..*" Payment : tahsilat geçmişi
    Membership "1" --> "0..*" CheckIn : ziyaret geçmişi
    IBusinessAnalyst <|.. GeminiBusinessAnalyst
    IStatisticsQuery <|.. EfStatisticsQuery
    IUnitOfWork <|.. EfUnitOfWork
~~~

Domain entity’leri factory/iş kuralı metotlarıyla tutarsız durumların oluşmasını önler. Generic koleksiyonlar servis sonuçlarını taşır. Domain ve uygulama hataları kullanıcı arayüzünde güvenli Türkçe mesajlara çevrilir.

## 5. Veri tabanı tasarımı

ER modeli [ER-DIAGRAM.md](../design/ER-DIAGRAM.md) içinde açıklanır. Sistem beş temel tablo kullanır:

| Tablo | Sorumluluk |
| --- | --- |
| members | Üye adı, isteğe bağlı iletişim bilgileri ve etkinlik durumu |
| membership_plans | Paket adı, süresi ve güncel liste fiyatı |
| memberships | Üye ve paket bağlantısı, satış anındaki ad/fiyat snapshotı, tarih aralığı ve iptal zamanı |
| payments | Üyelik tahsilatları, tutar, yöntem ve ödeme zamanı |
| check_ins | Üyelik ile ilişkili giriş ve çıkış zamanı |

Üyelik paketi, üyelik, tahsilat ve ziyaret ilişkileri foreign key ile kurulur. Geçmişi olan satırlar fiziksel silinmez. Foreign key davranışı RESTRICT’tir. Paket adı için case-insensitive unique index, üyelik tarihleri için kontrol kısıtları, geçerli ödeme yöntemleri için check constraint ve açık ziyaret için partial unique index bulunur. Ödeme bakiyesi ayrı bir kolonda saklanmaz; tahsilat toplamından hesaplanır.

## 6. Arayüz ve uygulama ekranları

Arayüz Sport Black & Orange temasını kullanır. Gerçek DevExpress WinForms ekranları, 1280×720 ve 125% DPI koşullarında T03 sırasında kontrol edildi. Üyeler, paketler, üyelik, ödeme, giriş/çıkış, dashboard ve AI ekranları için gerçek uygulama görüntüleri depodaki [screenshots klasöründedir](../screenshots/).

Dashboard örnek sentetik demo verisinde iki aktif üyeyi, yedi gün içinde bitecek bir üyeliği, 969,12 ₺ dönem tahsilatını ve bir bugünkü ziyareti gösterdi. Borç toplamı 1.500,00 ₺ idi. Bu değerler T03 demo günlüğü ve uygulama ekranıyla doğrulandı.

## 7. Gemini entegrasyonu

Gemini Business Analyst, seçilen tarih aralığının hesaplanmış toplu metriklerini alır. Üye adı, telefon, e-posta, kimlik, bağlantı bilgisi veya ödeme açıklaması modele gönderilmez. Model cevabı veritabanına yazılmaz.

Uygulama içinden iki gerçek analiz başarılı oldu. T03 kaydındaki son doğrulama gemini-3.5-flash-lite modelinde HTTP 200 ve 1,346 saniye gösterir. Önceki model denemelerindeki 503 ve zaman aşımı da [doğrulama günlüğünde](../verification/PROGRESS.md) kayıtlıdır. Sahte AI cevabı kullanılmadı.

## 8. Testler ve kalite incelemesi

| Kontrol | Sonuç |
| --- | --- |
| Release build | Başarılı, 0 hata; 1 DX1000 uyarısı |
| Birim testleri | 54/54 geçti, 0 atlandı |
| PostgreSQL entegrasyon testleri | 48/48 geçti, 0 atlandı |
| GitHub’dan temiz klon testleri | Aynı 54 birim ve 48 entegrasyon testi geçti |
| NuGet güvenlik denetimi | Denetlenen paketlerde bilinen açık bulunmadı |
| Gizli bilgi taraması | Mevcut anahtar/parola değerleri ile güncel Git geçmişinde eşleşme bulunmadı |
| Katman kontrolü | Domain/UI içinde doğrudan DbContext veya SQL erişimi bulunmadı |
| Performans incelemesi | Dashboard sonuçları üst sınırla alınır ve tablo indeksleri doğrulandı; yük testi yapılmadı |
| Biçim denetimi | Ek dotnet format kontrolü satır sonu/boşluk tutarsızlıkları bildirdi; geniş otomatik biçim değişikliği uygulanmadı |

Komutlar ve doğrulama sınırları [TEST-RESULTS.md](../verification/TEST-RESULTS.md) belgesindedir. Temiz klonda uygulama UI’sini başlatıp yeni kurulum uçtan uca senaryosu bu gün tekrarlanmadı. DX1000 lisans kapısı açık olduğundan işlem lisans uygunluğu netleşene kadar bekletildi. Önceki gerçek UI akışları T03’te kaydedilmiştir.

## 9. Karşılaşılan sorunlar ve çözümler

- PostgreSQL kurulumunda Windows’un dil ve bölge ayarlarını değiştirmeden ICU tr-TR yerel ayarı kullanıldı. UTF-8 yazma, sıralama ve arama testleri geçti.
- Gemini modelindeki zaman aşımından sonra canlı model listesi denetlendi. Uygulamanın varsayılan modeli gemini-3.5-flash-lite seçildi ve uygulama içinden gerçek analizle doğrulandı.
- Release build, DevExpress DX1000 uyarısıyla tamamlandı. Resmî DevExpress koşulları incelendikten sonra dağıtım etiketi durduruldu. Uyarıyı susturmak veya değerlendirme bileşenlerini release’e gömmek yerine lisans kanıtı bekleniyor.
- T04 formatter taraması, .editorconfig satır sonu ayarı ile kaynak dosyalarının çoğunlukla kullandığı LF biçimi arasındaki farkı gösterdi. Bu kontrol raporlandı; çok sayıda satırı değiştirecek otomatik biçim uygulaması yapılmadı.

## 10. Sonuç, repository ve yapay zekâ desteği

Üye, paket, üyelik, ödeme, ziyaret, dashboard ve Gemini akışları test ve T03 UI kanıtıyla doğrulandı. Gün 4’te 102 test tekrar geçti. Proje GitHub’da release candidate olarak bulunmaktadır: https://github.com/Halit1elnehsen/GymCore-AI

DevExpress lisansı ve temiz kurulumdaki UI uçtan uca kontrolü tamamlanmadan v1.0.0 yayımlanmadı. Yerel rapor teslim nüshası bu lisans kısıtını ve doğrulama sınırlarını açıkça belirtir.

Kod, test senaryosu ve dokümantasyon geliştirme sürecinde OpenAI Codex/ChatGPT desteği kullanıldı. Nihai çalışma, test sonuçları ve kapsamı öğrenci tarafından gözden geçirilmelidir.

### Kaynaklar

1. Dönem Projesi Föyü, s.1–4, öğretim elemanı tarafından verilen gereksinimler.
2. GymCore AI Approved v1.0 tasarım belgesi ve dört günlük Master Plan, bu repository.
3. [DevExpress .NET lisans anahtarı ve DX1000](https://docs.devexpress.com/GeneralInformation/405494/trial-register/set-up-your-dev-express-license-key).
4. [DevExpress Universal EULA, bölüm 1.4](https://www.devexpress.com/support/eulas/universal.xml).
5. [Gemini API generateContent](https://ai.google.dev/api/generate-content) ve [yapılandırılmış çıktı](https://ai.google.dev/gemini-api/docs/structured-output).
