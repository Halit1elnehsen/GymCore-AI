# GymCore AI

GymCore AI, tek şubeli bir spor salonunun üyelerini, paketlerini, üyelik satışlarını, tahsilatları, giriş-çıkış kayıtlarını ve dashboard istatistiklerini yöneten C# Windows Forms uygulamasıdır. PostgreSQL ve EF Core veri katmanını sağlar. Gemini Business Analyst yalnızca onaylanan toplu ölçüleri analiz eder.

## Güncel kaynak sürümü — açık gri-mor arayüz

`main`, yerelde bekleyen açık gri-mor Windows masaüstü arayüz kaynaklarını içerir. `ThemeManager` zemini `#F5F6FA`, yüzeyleri beyaz, vurguyu `#604AE1` olarak tanımlar. Dashboard dört KPI, haftalık ziyaret/altı aylık tahsilat grafiği, Gemini kartı, yenileme listesi, hızlı giriş ve son ziyaretleri içerir. Yoğun saat göstergesi son 30 günlük ziyaretlerden hesaplanır. Clean Architecture, PostgreSQL ve DevExpress WinForms korunur.

Bu, kaynak kodu eşitlemesidir. Güncel UI için tam Release derlemesi, canlı bütün form/klavye testleri ve 1280×720/%125 DPI birleşimi doğrulanmış değildir. Sol menü grupları kaynakta açık ve devre dışıdır; başlığa tıklayarak açma/kapama isteği henüz uygulanmadı. [İnceleme ve doğrulama sınırları](docs/verification/SOURCE-SYNC.md).

## Final teslim durumu

Final release **beklemede**. Son bağımsız demo hazırlığında 74 birim testi ve `gymcore_demo` içinde 5 yeni entegrasyon testi geçti. Önceki `gymcore_test` paketinin 49/49 sonucu tarihsel kayıttır; bu son hazırlıkta korunan test DB'sine yazılmaması için yeniden koşulmadı. QuestPDF hizmetinin önceki gerçek `gymcore` toplu metrik [örneği](docs/report/examples/GymCore_Toplu_Isletme_Raporu_2026-12-22.pdf) korunur; yeni [sentetik demo PDF'si](docs/report/examples/GymCore_Demo_Toplu_Rapor_2026-12-27.pdf) eklendi. Gerçek Gemini adaptör çağrısı demo toplu ölçüleriyle 3104 ms'de doğrulandı; güncel GUI testi değildir.

DX1000 uyarısı DevExpress trial lisansının kurulu olduğunu gösteriyor. Güncel WinForms EULA trial koşulları uygulama oluşturmayı ve DevExpress dosyalarının dağıtımını yasaklıyor. Kullanıcı bu proje için üniversite/DevExpress’ten yazılı ücretsiz izin alıyor. PDF düğmesi, eksiksiz güncel form görüntüleri, tam Release çözüm derlemesi, Setup.exe/kurulum testleri ve 1280×720/%125 DPI doğrulaması açık kalır. Bu kaynak yayını DevExpress dağıtım hakkı veya ürün release onayı sağlamaz. Açık maddeler [final raporda](docs/report/REPORT.md) gösterilmiştir.

## Özellikler

- Üye ve paket kayıtları, arama ve durum yönetimi
- Üyelik satışı, ardışık yenileme ve kurallı iptal
- Kısmi/tam ödeme ve borç bakiyesi
- Geçerli üyelik ile giriş ve manuel çıkış
- Veritabanından hesaplanan dashboard istatistikleri
- Gemini API ile yalnızca toplu iş metriklerinden analiz
- PostgreSQL migration’ları ve açık onay gerektiren, boş kontrollü demo seed

## Mimari ve teknoloji

Clean Architecture + Modular Monolith. DevExpress WinForms Presentation, use-case/port/DTO Application, altyapı bağımsız Domain ve PostgreSQL/Gemini Infrastructure katmanları.

| Bileşen | Sürüm |
|---|---|
| .NET SDK | 10.0.401 |
| PostgreSQL | 18.7, UTF-8, ICU tr-TR |
| EF Core Design / dotnet-ef | 10.0.16 |
| Npgsql EF Core provider | 10.0.4 |
| DevExpress WinForms | 26.1.7 |
| QuestPDF | 2026.9.2 Community License (akademik öğrenme/kullanım koşulları) |
| Gemini varsayılanı | gemini-3.5-flash-lite |
| xUnit | 2.9.3 |

DevExpress lisans dosyasını, NuGet kimlik doğrulamasını, bağlantı dizesini veya Gemini anahtarını Git’e eklemeyin.

## Resmî uygulama simgesi

Kullanıcının sağladığı [GymCore-AI.ico](src/GymCore.Presentation/Resources/GymCore-AI.ico) resmî simgedir. EXE için `ApplicationIcon`, başlık/görev çubuğu için ortak form simgesi aynı dosyaya bağlıdır. Windows masaüstündeki mevcut kısayolun ikon bağlantısı yerelde güncellendi. [Setup ikon hazırlığı](packaging/windows/README.md) ve [doğrulama kaydı](docs/verification/APP-ICON.md) mevcuttur. Gerçek GymCore EXE'si yeniden derlenmedi; mevcut dosyanın başlık/görev çubuğu simgesi değişmiş olarak sunulmaz. Setup.exe henüz yoktur; paket ve kurulum doğrulaması açık kalır.

## Yerel yapılandırma

PowerShell’de bağlantı ve anahtarları yalnızca geçerli kullanıcı oturumuna ayarlayın. Değerleri gerçek makineye göre girin ve buraya veya repoya yazmayın.

```powershell
$env:ConnectionStrings__GymCore = "Host=localhost;Port=5432;Database=gymcore;Username=<yerel-kullanıcı>;Password=<yerel-parola>"
$env:ConnectionStrings__GymCoreTest = "Host=localhost;Port=5432;Database=gymcore_test;Username=<test-kullanıcısı>;Password=<test-parolası>"
$env:GEMINI_API_KEY = "<Gemini API anahtarı>"
```

Bu depodaki çalışma sürümünü uygulama olarak derlemek için DevExpress EULA’sına uygun yetkili lisans/feed gerekir. Migration komutlarını yalnız güvenli, doğru isimli veritabanında çalıştırın. Üretim veritabanını test veya seed hedefi yapmayın.

## Test

```powershell
dotnet test tests/GymCore.UnitTests/GymCore.UnitTests.csproj -c Release --no-restore
dotnet test tests/GymCore.IntegrationTests/GymCore.IntegrationTests.csproj -c Release --no-restore
```

22.12.2026 kaynak eşitleme kontrolünde 61/61 birim ve 49/49 PostgreSQL entegrasyon testi geçmişti. 27.12.2026 bağımsız hazırlığında 74/74 birim ve yalnız yeni demo grubunda 5/5 gerçek DB testi geçti. Eski integration fixture yalnız `gymcore_test` kabul eder; yeni demo testleri ayrı ve yalnız `gymcore_demo` şemalarındadır. Yukarıdaki tam integration komutu iki güvenli bağlantının da yapılandırılmasını gerektirir. Tam çözüm/WinForms Release derlemesi bu kontrolde yapılmadı.

## Hazır sentetik veri ortamı

`gymcore_demo`, mevcut `gymcore` ve `gymcore_test` hedeflerinden ayrıdır. 15 sentetik kişi, 3 paket, 15 üyelik, 15 ödeme ve 13 ziyaret hazırlandı. İlk Dashboard sorgusu 11 aktif kişi, 3 yaklaşan bitiş, 18900 TRY tahsilat ve bugün 2 giriş verdi. Yeniden seed hiçbir satırı değiştirmedi; üretim/test bağlantı korumaları gevşetilmedi.

```powershell
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release -- prepare --save-user-setting
dotnet test tests/GymCore.IntegrationTests/GymCore.IntegrationTests.csproj -c Release --no-restore --filter FullyQualifiedName~PresentationDemoIntegrationTests
```

Masaüstündeki **GymCore AI Demo Hazirlik** kısayolu yalnız komut aracını açar. Gerçek GymCore GUI'si demo başlangıcına henüz bağlanmadı; hazır Dashboard açan GUI kısayolu, demo banner'ı, menü/düğme düzeltmeleri ve PDF UI akışı yetkili DevExpress build'ini bekler. [Hazırlık sonucu](docs/verification/DEMO-PREPARATION.md) · [Araç kullanımı](tools/GymCore.Demo/README.md) · [UX/olay incelemesi](docs/verification/UX-WORKFLOW-AUDIT.md).

## Ekran görüntüleri ve belgeler

- [T03 ekran görüntüsü arşivi](docs/screenshots/archive/2026-12-13-black-orange/) yalnızca tarihli eski tema kanıtıdır; bu görseller final PDF ve PowerPoint’ten çıkarıldı.
- [Final rapor (PDF)](docs/report/GymCore_AI_Final_Raporu_2026-12-22.pdf) — föy/şablon uygunluk matrisleri ve gerçek PDF çıktı örneği içerir; UI/Setup açıkları doğrulanmış engel olarak kalır.
- PDF rapor hizmeti gerçek `gymcore` DB’den toplu metrikleri yerel olarak üretir; UI’den çağırma ve form ekran görüntüleri lisans kapısı nedeniyle beklemede.
- [Sunum dosyası (.pptx)](docs/report/GymCore-AI-Sunum.pptx) — yedi slayt; eski arayüz görüntüleri çıkarıldı, güncel gerçek ekran görüntülerinin eksikliği belirtiliyor.
- [Sunum konuşma akışı ve 6 dakikalık demo senaryosu](docs/report/SUNUM.md) — izin/build önkoşulları ve sentetik demo akışı.
- [WiX Toolset v6 Burn](https://github.com/wixtoolset/wix) ücretsiz kurulum aracı adayıdır; GymCore Setup.exe ve temiz kurulum testi DevExpress uygulama dağıtım hakkı doğrulanana kadar yapılmadı.
- [Raporun metin sürümü](docs/report/REPORT.md) — rapor içeriği ve kaynaklar; uygulama release durumu BLOCKED.
- [ER diyagramı](docs/design/ER-DIAGRAM.md)
- [Test kaydı](docs/verification/TEST-RESULTS.md)

## Repository

[GitHub: Halit1elnehsen/GymCore-AI](https://github.com/Halit1elnehsen/GymCore-AI)
