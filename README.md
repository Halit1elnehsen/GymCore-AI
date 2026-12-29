# GymCore AI · Standart Windows Forms

Tek şubeli spor salonunda kişi ve paket kayıtlarını, üyelik satışlarını, tahsilatları ve ziyaretleri takip eden C# masaüstü uygulaması. Genel Bakış ekranı PostgreSQL ölçümlerini gösterir. AI Asistan seçilen dönemin toplu verilerini Gemini ile yorumlar.

**Ders şartı açık.** Bu dal standart Windows Forms kullanır. Föy §2.2 DevExpress ister. Öğretim elemanından istisna onayı alınmadı. [DevExpress kaynakları](https://github.com/Halit1elnehsen/GymCore-AI/tree/review/demo-dashboard) ve [main](https://github.com/Halit1elnehsen/GymCore-AI/tree/main) ayrı tutulur. Otomatik kod, test ve belge üretiminde OpenAI Codex ve ChatGPT desteği kullanıldı.

![Demo başlangıcı](docs/report/standard/screens/dashboard.png)

## Teslim dosyaları

- [Windows x64 kurulum paketi ve SHA-256](https://github.com/Halit1elnehsen/GymCore-AI/releases/tag/winforms-appearance-preview-20261229) · İmzasız teknik ön sürüm
- [Final raporu](docs/report/standard/GymCore-Final.pdf) · [Uygulamanın PDF çıktısı](docs/report/standard/GymCore-Demo.pdf)
- [PowerPoint](docs/report/GymCore-AI-Sunum.pptx) · [Canlı gösterim](docs/report/SUNUM.md)
- [Gerçek ekranlar](docs/report/standard/screens) · [ER veri modeli](docs/design/ER-DIAGRAM.md) · [Gereksinim karşılaştırması](docs/report/REPORT.md)

Önceki tarihli raporlar ve test kayıtları tarihçedir. Bu dalın güncel kanıtları yukarıdaki bağlantılardadır.

## Standard ve Demo aynı arayüzdür

Her iki kısayol aynı exe dosyasını çalıştırır. Demo kısayolu yalnız --demo argümanını ekler. MainForm, Dashboard, formlar, renkler, ikonlar ve iş kuralları ortaktır. Veri ve Demo ibaresi dışındaki görünüm aynı kalır.

![Aynı veriyle karşılaştırma](docs/report/standard/screens/mode-comparison.png)

## Windows kurulumu

1. Windows x64 üzerinde PostgreSQL 18 hizmetini hazırlayın. Kurucu .NET 10 çalışma zamanını içerir. PostgreSQL, veritabanı şeması ve API anahtarını içermez. İlk veri hazırlığı için kaynak kodu bu daldan alın ve .NET 10 SDK kurulu bir geliştirme ortamı kullanın.
2. Windows kullanıcı ortam değişkenlerini yalnız kullanılacak mod için tanımlayın. Normal mod için `ConnectionStrings__GymCore` yalnız `gymcore` veritabanını hedefler. Demo için `ConnectionStrings__GymCoreDemo` yerel `gymcore_demo` hedefine ait Npgsql bağlantı değeridir. Sunucu, port, veritabanı adı, kullanıcı ve parolayı yerelde ayarlayın. Demo ayarında özel şema veya Options kullanmayın. Kalıcı ortam değişkenleri kullanıcının işlemlerince okunabilir. Kısıtlı yetkili hesap tercih edin.
3. Gemini için `GEMINI_API_KEY` tanımlayın. İsteğe bağlı `GEMINI_MODEL` yoksa varsayılan model `gemini-3.5-flash-lite` olur. Değişkenler değiştiğinde terminali ve uygulamayı yeniden açın. Gizli değerleri Git'e veya ekran görüntülerine eklemeyin.
4. Kaynak klasöründe aşağıdaki hazırlığı yapın. Demo komutu yerel veritabanını oluşturmak için gerekli izinlere ihtiyaç duyar. Mevcut işaretli demo kayıtlarını korur. Yeniden çalıştırma tarihleri ve operatör işlemlerini sıfırlamaz.

```powershell
git switch alternative/standard-winforms
dotnet tool restore
dotnet restore GymCore.sln
dotnet run --project tools/GymCore.Demo -c Release -- prepare
dotnet run --project tools/GymCore.Demo -c Release -- status
```

5. Normal mod için ayrı, boş bir UTF-8 ve tr-TR ICU veritabanı hazırlayın. Sadece yeni ve doğrulanmış `gymcore` hedefinde ilk şemayı aşağıdaki komutla uygulayın. Mevcut işletme verisine otomatik geçiş yapmayın. Demo için bu adım gerekmez.

```powershell
dotnet ef database update --project src/GymCore.Infrastructure --startup-project src/GymCore.Presentation --configuration Release
```

6. GitHub paketinin SHA-256 özetini `Get-FileHash .\Setup.exe` ile kontrol edin. [Kurulum istemini](docs/report/standard/screens/install.png) inceleyip Tamam'a basın. [Sonuç penceresini](docs/report/standard/screens/complete.png) kapatın. Paket kullanıcı profilinde Programs altında GymCore Standard klasörüne kurulur. Var olan kurulum veya kısayolların üzerine yazmaz.
7. **GymCore AI Demo** simgesinde SENTETİK DEMO ibaresini kontrol edin. **GymCore AI Standard** gerçek salon verilerine bağlanır. Demo doğrulanamazsa gerçek veritabanına geri dönüş yapılmaz.

## Günlük kullanım

| Ekran | Ana düğmeler |
|---|---|
| Üyeler | Yeni üye, Üye detayları, Düzenle, İşlemler |
| Paketler | Yeni paket, Düzenle, İşlemler |
| Üyelikler | Yeni üyelik, Üyeliği yenile, Ödeme al, İşlemler |
| Ödemeler | Ödeme al, Ödeme detayları |

Aktifleştirme, pasifleştirme ve silme İşlemler menüsündedir. Üyelik menüsü duruma göre Dondur, Dondurmayı kaldır veya İptal et sunar. Geleceğe planlanan dondurma da buradan kaldırılabilir.

Üye detaylarında o kişiye ait kayıtlar ve Yeni üyelik işlemi bulunur. Üyelik detaylarına İşlemler menüsünden ulaşılır. Ödeme ve dondurma geçmişleri detay sekmelerindedir. Ad araması yazıldıkça çalışır. Liste işlem, arama, filtre ve ekran seçimi sonrasında güncellenir. Seçili kayıt listede kalıyorsa seçimi korunur.

## Üye durumları ve güvenli silme

Üyeler ekranında Tümü, Aktif ve Pasif filtreleri ad aramasıyla birlikte çalışır. Pasif satırın İşlemler menüsünde Aktifleştir görünür, Pasife al sunulmaz ve açıklama gösterilir. Aktifleştirme mevcut kişiyi ve işlem geçmişini korur, yeni üyelik oluşturmaz. Geçmişsiz kayıt yalnız açık onayla silinir. İptal edilmiş üyelik dahil herhangi bir işlem geçmişi varsa kalıcı silme engellenir. Kontrol üye kilidi altında yeniden yapılır.

## Üyelik dondurma ve ödeme

Üyelikler ekranındaki Dondur, Dondurmayı kaldır ve Dondurma geçmişi aynı kişi ve sözleşme kimliğiyle çalışır. Başlangıç dahil, bitiş hariçtir. Dondurma sırasında giriş engellenir. Bitiş tarihi planlanan günler kadar uzar, erken kaldırmada yalnız geçen günler korunur. Aynı gün kaldırmada uzatma sıfırdır. Açık ziyaret, geçersiz tarih, boş neden ve başka üyelikle çakışma reddedilir.

Ödeme al güncel üyelik bakiyesini yeniden okur. Kısmi ve tam tahsilat sonrası bakiye yenilenir. Borcu olmayan ve iptal edilmiş sözleşmelerde açıklama gösterilir.

### Mevcut kurulumun veri şemasını yükseltme

Yeni sürüm membership_freezes tablosunu gerektirir. Eski uygulamaları kapatıp kaynak klasöründe aşağıdaki komutları çalıştırın. Araç yalnız bu incelenmiş ek migrasyonu, doğrulanmış yerel hedefte uygular. Önce PostgreSQL 18 pg_dump ile yedek alır, yedeği doğrular ve mevcut iş satırlarının özetlerini karşılaştırır. Yedekler kullanıcı profilinde GymCore/Backups altında korunur. Şifre ve bağlantı bilgileri yazdırılmaz. Yeni bilgisayarda ilk kurulum için yukarıdaki veri hazırlığı geçerlidir.

```powershell
dotnet run --project tools/GymCore.Migrate -c Release -- gymcore
dotnet run --project tools/GymCore.Migrate -c Release -- gymcore_demo
```

Kurucu var olan uygulama klasörünün üzerine yazmaz. Yükseltirken önce mevcut uygulama klasörünü ve iki kısayolu yedekleyin. Veritabanını silmeyin. SQL incelemesi için [migrasyon](docs/verification/migrations/AddMembershipFreezes.sql), düğme kontrolleri için [test kaydı](docs/verification/button-checks) bulunur.

## Geliştirme ve test

Visual Studio 2026 veya .NET 10 CLI ile çalışın. Formlar kısa ömürlü servis kapsamı açar. Application işlem akışlarını ve arayüzleri, Domain üyelik ve ödeme kurallarını, Infrastructure EF Core, Npgsql, QuestPDF ve Gemini erişimini içerir.

```powershell
dotnet build GymCore.sln -c Release
dotnet run --project src/GymCore.Presentation -c Release -- --demo
dotnet test tests/GymCore.UnitTests -c Release
dotnet test tests/GymCore.IntegrationTests -c Release --filter FullyQualifiedName~PresentationDemoIntegrationTests
dotnet run --project tests/GymCore.WinFormsSmoke -c Release -- tmp/ilk-deneme
# UI ve dış servisi ayrı denemek için yeni boş klasörler kullanın.
dotnet run --project tests/GymCore.WinFormsSmoke -c Release -- tmp/ui-denemesi --skip-ai
dotnet run --project tests/GymCore.WinFormsSmoke -c Release -- tmp/ai-denemesi --ai-only
./packaging/StandardSetup/Build.ps1
```

WinForms testi etkileşimli Windows oturumu, yeni bir çıktı klasörü, demo şemasını oluşturma izni ve gerçek Gemini erişimi gerektirir. Ağ çağrısı kullanım kotası tüketebilir. Test yalnız kendi geçici şemasını siler. Diğer entegrasyon testleri ayrıca ayrılmış `gymcore_test` ayarı gerektirir. Uygulama dağıtımı için kurulum betiğinin ürettiği setup klasörünü kullanın.

Son kontrolde 95 birim ve 61 PostgreSQL entegrasyon testi geçti. Standard ve Demo formları geçici sentetik şemada uçtan uca denendi. Normal veritabanında yalnız açılış ve okuma kontrolü yapıldı. Yalıtılmış satış denemesi 11 aktif üyeden 12'ye ve 18.900 TL'den 21.900 TL'ye geçişi açıklar. Günlük değerler zamanla değişir.

Günlük arayüz kontrolü her modda 86 işlem eylemi, dokuz detay eylemi ve iki gerçek AI eylemi olarak ayrı kaydedildi. --skip-ai kaydı başarılı AI analizi anlamına gelmez. İki ayrı --ai-only kontrolünde gerçek yanıt doğrulandı.

## Gece modu ve akıcı geri bildirim

Sol menüden Gece modu/Gündüz modu arasında geçiş yapabilirsiniz. Tercih bilgisayarınızdaki kullanıcı profilinde saklanır. AI analizi sırasında dönen halka, geçen süre ve bekleme açıklaması görünür; istek bittiğinde gerçek sonuç gösterilir. Yapay bekleme süresi yoktur. Ekran geçişleri kısadır ve Windows'un hareket tercihine uyar.

[Canlı test kanıtları ve gece modu görüntüsü](docs/verification/APPEARANCE.md)
