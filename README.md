# GymCore AI

Spor salonlarında üyelik, tahsilat ve giriş/çıkış takibi için geliştirilmiş C# Windows masaüstü uygulaması. Tek şubeli ve tek operatörlü kullanım için tasarlanmıştır. PostgreSQL verilerini Dashboard’da gösterir, Gemini ile dönem analizi yapar ve PDF işletme özeti üretir.

**Proje sahibi:** [Halit1elnehsen](https://github.com/Halit1elnehsen) · Fırat Üniversitesi, YMH219 Nesne Tabanlı Programlama dönem projesi

> Bu dal **standart WinForms alternatifidir**. Hocanın föyünde DevExpress zorunludur. Öğretim elemanının istisna onayı henüz alınmadığından bu sürüm DevExpress şartını karşılıyor olarak sunulmaz. Özgün [main](https://github.com/Halit1elnehsen/GymCore-AI/tree/main) ve [DevExpress dalı](https://github.com/Halit1elnehsen/GymCore-AI/tree/review/demo-dashboard) korunur.

## Teslim dosyaları

| Dosya | Bağlantı |
|---|---|
| Windows x64 Setup.exe ve SHA-256 | [Güncel kurulum paketi](https://github.com/Halit1elnehsen/GymCore-AI/releases/tag/winforms-appearance-preview-20261229) |
| Final proje raporu | [PDF raporu](docs/report/standard/GymCore-Final.pdf) |
| Sunum | [PowerPoint](docs/report/GymCore-AI-Sunum.pptx) |
| Uygulamanın gerçek PDF çıktısı | [Örnek işletme raporu](docs/report/standard/GymCore-Demo.pdf) |
| Öğretmen şartlarının kontrolü | [Gereksinim ve kanıt matrisi](docs/report/REPORT.md) |
| Canlı gösterim hazırlığı | [Demo senaryosu](docs/report/SUNUM.md) |

Kişisel öğrenci bilgilerini içeren ders nüshası yerelde saklanır. Kamuya açık rapor öğrenci numarası veya gerçek üye bilgileri içermez. Kurulum imzasız bir teknik ön sürümdür.

## Güncel arayüz

### Gündüz görünümü

![Gündüz görünümü, yalıtılmış sentetik test](docs/report/standard/screens/light-dashboard.png)

### Gece görünümü

![Kurulu Demo uygulamasının gece görünümü](docs/report/standard/screens/night-installed-demo.png)

Tema düğmesi sol menüde **AI Asistan** seçeneğinin altındadır. Tercih kullanıcı profilinde saklanır. AI isteği sırasında dönen halka, geçen süre ve bekleme açıklaması görünür. Ekran geçişleri Windows’un hareket tercihine uyar. Görüntüler farklı sentetik veri durumlarını gösterdiği için kart değerleri aynı olmak zorunda değildir.

## Özellikler

- **Üyeler:** Kişi kaydı, arama, Tümü/Aktif/Pasif filtresi, düzenleme ve detaylar. Geçmişsiz silme onay ister; geçmişi olan kişi pasife alınabilir ve tekrar aktifleştirilebilir.
- **Paketler:** Paket adı, süre, fiyat ve aktiflik. Sonraki fiyat değişiklikleri önceki sözleşmeleri değiştirmez.
- **Üyelikler:** Aktif kişiyle aktif paketi ilişkilendirme, yenileme, uygun sözleşmede iptal ve çakışma kontrolü.
- **Ödemeler:** Kısmi/tam tahsilat, kalan borç ve ödeme geçmişi. Fazla veya sıfır ödeme reddedilir.
- **Dondurma:** Tarih ve neden kaydı, giriş engeli ve bitiş tarihi uzatımı. Erken kaldırmada yalnız geçen günler korunur.
- **Giriş/Çıkış:** Geçerli üyelik denetimi ve açık ziyaret takibi. Borçlu fakat geçerli üyeliği olan kişi giriş yapabilir.
- **Dashboard:** Dört istatistik kartı, haftalık giriş, altı aylık tahsilat, üyelik dağılımı, yoğun saatler ve yenileme tabloları.
- **AI ve PDF:** Gemini’ye yalnız toplu ölçümler gönderilir. PDF raporu son 30 günlük işletme özetini üretir.

Ana araç çubukları sade tutulur. Aktifleştirme, pasifleştirme, silme, dondurma ve iptal gibi ikincil eylemler **İşlemler** menüsündedir. Geçmişler detay sekmelerinde yer alır. Listeler işlem sonrası otomatik güncellenir.

## Teknolojiler ve mimari

| Alan | Kullanılan teknoloji |
|---|---|
| Dil ve masaüstü | C#, .NET 10, Windows Forms |
| Veritabanı | PostgreSQL 18, UTF-8, Türkçe ICU yerel ayarı |
| Veri erişimi | Entity Framework Core 10.0.16, Npgsql sağlayıcısı 10.0.4 |
| AI | Gemini API, HttpClient; varsayılan model `gemini-3.5-flash-lite` |
| PDF | QuestPDF 2026.9.2 |
| Doğrulama | xUnit, PostgreSQL entegrasyon testleri, gerçek WinForms kontrol olayları |

Clean Architecture dört projeden oluşur. `Domain` iş kurallarını, `Application` kullanım senaryolarını ve sözleşmeleri, `Infrastructure` veri/API/PDF uyarlayıcılarını, `Presentation` ortak Windows arayüzünü içerir. `Program.cs` bağımlılıkları bağlar. Formlar kısa ömürlü servis kapsamı açar.

[ER modeli](docs/design/ER-DIAGRAM.pdf) · [UML diyagramları](docs/design/UML-Freezing.pdf) · [Gantt](docs/design/GANTT.pdf)

## Standard ve Demo

| Mod | Veritabanı | Açılış |
|---|---|---|
| Standard | `gymcore` | GymCore AI Standard kısayolu |
| Demo | `gymcore_demo` | GymCore AI Demo kısayolu, `--demo` argümanı |

İki mod aynı exe, formlar ve iş kurallarını kullanır. Demo başlangıç verisi 15 sentetik üye ve 3 paket içerir. Üyelik, ödeme ve ziyaretler ilişkilidir. Hazırlık komutu tekrar çalıştırıldığında verileri çoğaltmaz veya operatörün işlemlerini sıfırlamaz. Demo açılamazsa Standard veritabanına geri dönüş yapılmaz.

## Kurulum

### 1. Kaynak kodunu ve ortamı hazırlayın

Windows x64 ve çalışan PostgreSQL 18 hizmeti gerekir. Setup .NET çalışma zamanını içerir. Veritabanı şeması ve ilk demo hazırlığı için .NET 10 SDK kurulu bir geliştirme ortamı kullanın. Visual Studio 2026 veya .NET CLI ile çalışabilirsiniz.

```powershell
git clone --branch alternative/standard-winforms --single-branch https://github.com/Halit1elnehsen/GymCore-AI.git
cd GymCore-AI
dotnet tool restore
dotnet restore GymCore.sln
```

ZIP indirecekseniz GitHub’da önce **alternative/standard-winforms** dalını seçin.

### 2. Yerel bağlantı ayarlarını tanımlayın

Windows kullanıcı ortam değişkenlerini yalnız kullanılacak mod için ekleyin. Bağlantı değerini sunucu, port, veritabanı, kullanıcı ve parola alanlarıyla yerelde oluşturun.

| Değişken | Amaç |
|---|---|
| `ConnectionStrings__GymCore` | Standard için yalnız `gymcore` hedefi |
| `ConnectionStrings__GymCoreDemo` | Demo için yerel `gymcore_demo` hedefi; özel şema/Options kullanmayın |
| `GEMINI_API_KEY` | Gemini erişimi; AI kullanımı için gerekir |
| `GEMINI_MODEL` | İsteğe bağlı model seçimi |

Parola ve API anahtarını kaynak koda, sohbete veya GitHub’a yazmayın. Ortam değişkenleri aynı kullanıcı hesabındaki işlemlerce okunabilir. Kısıtlı yetkili veritabanı hesabı kullanın. Değişiklik sonrası terminali ve uygulamayı yeniden açın.

### 3. Veritabanı şemasını hazırlayın

Yeni Standard kurulumu için önce boş bir UTF-8, Türkçe ICU `tr-TR` veritabanı oluşturun. Yalnız yeni ve doğrulanmış `gymcore` hedefinde ilk şemayı uygulayın:

```powershell
dotnet ef database update --project src/GymCore.Infrastructure --startup-project src/GymCore.Presentation --configuration Release
```

Demo bağlantısını yerel `gymcore_demo` için tanımladıktan sonra:

```powershell
dotnet run --project tools/GymCore.Demo -c Release -- prepare
dotnet run --project tools/GymCore.Demo -c Release -- status
```

Mevcut eski şemayı yükseltecekseniz [yedekli migrasyon yönergesini](docs/verification/MIGRATION-GUIDE.md) izleyin. İş veritabanını silmeyin.

### 4. Setup.exe’yi çalıştırın

[Sürüm sayfasından](https://github.com/Halit1elnehsen/GymCore-AI/releases/tag/winforms-appearance-preview-20261229) Setup.exe ve SHA256SUMS.txt dosyalarını indirin. `Get-FileHash .\Setup.exe` sonucunu karşılaştırın. [Kurulum istemini](docs/report/standard/screens/install.png) onaylayın, [tamamlanma penceresini](docs/report/standard/screens/complete.png) kapatın.

Kurulum `%LOCALAPPDATA%\Programs\GymCore Standard` konumuna yapılır. Masaüstündeki iki kısayol terminal açmadan uygulamayı başlatır. Demo’da **SENTETİK DEMO** ibaresini kontrol edin. Kurucu PostgreSQL’i kurmaz, veritabanı oluşturmaz ve gizli ayarları toplamaz.

Kurucu var olan uygulama klasörünün veya aynı adlı kısayolların üzerine yazmaz. Güncelleme öncesi uygulamayı kapatıp bu klasörü ve kısayolları yedekleyin. Veritabanına dokunmayın.

## Testler ve doğrulama sınırları

Son uygulama sürümünde Release derlemesi 0 hata/uyarı verdi. **95 birim ve 61 PostgreSQL entegrasyon testi geçti.** Standard ve Demo aynı sentetik veriyle karşılaştırıldı. Her modda 86 UI işlem eylemi ve ayrı gerçek Gemini/bekleme görünümü kontrolleri doğrulandı.

```powershell
dotnet build GymCore.sln -c Release
dotnet test tests/GymCore.UnitTests -c Release
dotnet test tests/GymCore.IntegrationTests -c Release
```

Entegrasyon testleri için ayrı `gymcore_test` bağlantısı gerekir. Canlı UI yazma testleri kendi geçici şemalarını kullanır. Gerçek normal veritabanında yalnız okuma/açılış kontrolü yapılmıştır. [Ayrıntılı test kanıtları](docs/verification/APPEARANCE.md) kapsamı ve komutları açıklar.

**Açık kalanlar:** DevExpress akademik istisnası, sınıf konu kotası ve sunumu, yeni Windows temiz kurulum testi ve bağımsız 1280×720/%125 DPI kabul senaryosu. Pencere genişliği kontrolü bu DPI senaryosunun yerine geçmez.

## Katkı, AI desteği ve lisanslar

Proje sahibi gereksinimler, mimari/teknoloji kararları, plan ve iş kurallarına katkısını; PostgreSQL kurulumu ve manuel testlerini doğrulamıştır. Kod geliştirme, hata çözümü, otomatik test, arayüz ve teknik dokümantasyonda **OpenAI Codex ve ChatGPT desteği** kullanılmıştır. Kişisel katkı beyanı final raporundadır.

Standart paket DevExpress derlemeleri içermez. Bağımlılıkların lisans ve bildirimleri paketin `Notices` klasöründedir. QuestPDF, bu akademik kullanım için Community koşullarıyla değerlendirilmiştir. Bu durum DevExpress kullanım hakkı veya öğretmen istisnası sağlamaz.
