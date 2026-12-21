# GymCore AI

GymCore AI, tek şubeli bir spor salonunun üyelerini, paketlerini, üyelik satışlarını, tahsilatları, giriş-çıkış kayıtlarını ve dashboard istatistiklerini yöneten C# Windows Forms uygulamasıdır. PostgreSQL ve EF Core veri katmanını sağlar. Gemini Business Analyst yalnızca onaylanan toplu ölçüleri analiz eder.

## Final teslim durumu

Final release **beklemede**. DevExpress kullanmayan Release test projelerinde 61 birim testi ve 49 PostgreSQL entegrasyon testi geçti. QuestPDF rapor hizmeti `gymcore` DB’den yalnız toplu metrik okuyarak yerel PDF oluşturdu. Gemini adaptörü sentetik metriklerle gerçek API çağrısında başarılı sonuç verdi.

DX1000 uyarısı DevExpress trial lisansının kurulu olduğunu gösteriyor. Resmî WinForms EULA’sındaki trial koşulları uygulama oluşturmayı ve DevExpress dosyalarının dağıtımını yasaklıyor. PDF rapor use case’i ve Infrastructure generator’ı test edildi; DevExpress formunda PDF düğmesi henüz bağlanmadı. Son UI ekranları, 1280×720 ve %125 DPI testi, Setup.exe kurulumu, tam Release çözüm derlemesi ve v1.0.0 GitHub Release tamamlanmadı. Açık/kapalı maddelerin listesi [final raporda](docs/report/REPORT.md) ve [ilerleme kaydında](docs/verification/PROGRESS.md) tutulur.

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

Son otomatik testte 61/61 birim ve 49/49 PostgreSQL entegrasyon testi geçti. Integration fixture yalnız `gymcore_test` veritabanını kabul eder. Tam çözüm/WinForms Release derlemesi lisans koşulu nedeniyle bu kontrolde çalıştırılmadı.

## Ekran görüntüleri ve belgeler

- [T03 gerçek uygulama ekran görüntüleri](docs/screenshots/) 13.12.2026 tarihli koyu önceki temayı gösterir.
- [Final rapor (PDF)](docs/report/GymCore_AI_Final_Raporu_2026-12-21.pdf) — öğrenci adı ve numarası, kullanıcının açık GitHub yayımlama talimatıyla PDF kapağında yer alır.
- PDF rapor hizmeti gerçek `gymcore` DB’den toplu metrikleri yerel olarak üretir; UI’den çağırma ve form ekran görüntüleri lisans kapısı nedeniyle beklemede.
- [WiX Toolset v6 Burn](https://github.com/wixtoolset/wix) ücretsiz kurulum aracı adayıdır; GymCore Setup.exe ve temiz kurulum testi DevExpress uygulama dağıtım hakkı doğrulanana kadar yapılmadı.
- [Raporun metin sürümü](docs/report/REPORT.md) — rapor içeriği ve kaynaklar; uygulama release durumu BLOCKED.
- [ER diyagramı](docs/design/ER-DIAGRAM.md)
- [Test kaydı](docs/verification/TEST-RESULTS.md)

## Repository

[GitHub: Halit1elnehsen/GymCore-AI](https://github.com/Halit1elnehsen/GymCore-AI)
