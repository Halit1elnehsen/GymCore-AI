# GymCore AI

GymCore AI, tek şubeli bir spor salonunun üye, paket, üyelik, tahsilat ve manuel giriş/çıkış süreçlerini yöneten bir Windows masaüstü uygulamasıdır. Dashboard istatistikleri PostgreSQL’den hesaplanır. Gemini Business Analyst yalnızca onaylı toplu ölçüleri analiz eder.

## Proje durumu

Gün 4 kalite doğrulaması release candidate aşamasında. dotnet restore ve Release derlemesi başarılıdır. 54 birim ve 48 PostgreSQL entegrasyon testi, hem mevcut çalışma ağacında hem GitHub’dan temiz klonda geçti. Derlemede DevExpress DX1000 değerlendirme uyarısı bulunuyor. Lisans uygunluğu doğrulanana kadar v1.0.0 etiketi ve GitHub Release oluşturulmadı. Tam temiz kurulumda WinForms uygulamasını başlatma ve UI uçtan uca senaryosu bu nedenle T04’te yeniden yürütülmedi.

## Özellikler

- Üye ve paket kayıtları, arama ve durum yönetimi
- Üyelik satışı, ardışık yenileme ve uygun gelecekteki üyeliği iptal etme
- Kısmi/tam ödeme kaydı ve borç bakiyesi
- Üyelik geçerliyse borcu olan üyenin manuel girişi ve çıkışı
- Aylık tahsilat, aktif üye, yaklaşan bitiş ve giriş istatistikleri
- Gemini API ile yalnızca toplu iş ölçülerinden analiz
- PostgreSQL migration’ları ve yalnızca boş demo veritabanında çalışan sentetik seed

## Mimari

Clean Architecture ve Modular Monolith: DevExpress WinForms sunum katmanı, use case servisleri ve portları içeren Application katmanı, altyapı bağımsız Domain ve PostgreSQL/Gemini adaptörlerini içeren Infrastructure katmanı.

## Doğrulanmış sürümler

| Bileşen | Sürüm |
| --- | --- |
| .NET SDK | 10.0.401 |
| PostgreSQL | 18.7, UTF-8, ICU tr-TR |
| EF Core Design / dotnet-ef | 10.0.16 |
| Npgsql EF Core provider | 10.0.4 |
| DevExpress WinForms | 26.1.7 |
| Gemini varsayılan modeli | gemini-3.5-flash-lite |
| xUnit | 2.9.3 |

DevExpress bileşenleri için yetkili lisans ve NuGet erişimi gerekir. Depodaki paketin derlemesinde DX1000 değerlendirme uyarısı görülmüştür. DevExpress deneme lisansının kullanım koşullarını ve T04 release engelini [ortam doğrulama belgesinde](docs/verification/ENVIRONMENT.md) inceleyin.

## Kurulum ve yapılandırma

1. Windows x64, .NET 10 SDK, Visual Studio Windows masaüstü geliştirme bileşeni, PostgreSQL 18 ve DevExpress WinForms 26.1.7 için geçerli lisans/feed gerekir.
2. PostgreSQL’de ayrı gymcore ve gymcore_test veritabanları oluşturun. Her ikisini UTF-8 ve ICU tr-TR yerel ayarıyla yapılandırın. Mevcut veritabanlarını silmeyin veya sıfırlamayın.
3. PowerShell’de bağlantı bilgilerini yalnızca yerel ortam değişkenlerine koyun. Aşağıdaki değerler örnektir; gerçek parolayı Git’e eklemeyin:

    $env:ConnectionStrings__GymCore = "Host=localhost;Port=5432;Database=gymcore;Username=<yerel-kullanıcı>;Password=<yerel-parola>"
    $env:ConnectionStrings__GymCoreTest = "Host=localhost;Port=5432;Database=gymcore_test;Username=<test-kullanıcısı>;Password=<test-parolası>"
    $env:GEMINI_API_KEY = "<Gemini API anahtarı>"

   Gemini anahtarı yalnız analiz ekranı kullanılacaksa gerekir. GEMINI_MODEL boş bırakıldığında doğrulanan varsayılan model kullanılır.
4. Temiz yerel kurulumda ayrı migration ve runtime rolleri kullanın. Aşağıdaki SQL’i yalnız yeni/boş GymCore veritabanları için yetkili PostgreSQL hesabıyla çalıştırın. Var olan veritabanını silmeyin veya yeniden oluşturmayın.

    CREATE ROLE gymcore_migrator LOGIN PASSWORD '<yerel-migration-parolası>';
    CREATE ROLE gymcore_runtime LOGIN PASSWORD '<yerel-uygulama-parolası>';
    CREATE DATABASE gymcore OWNER gymcore_migrator ENCODING 'UTF8' TEMPLATE template0 LOCALE 'C' LOCALE_PROVIDER icu ICU_LOCALE 'tr-TR';
    CREATE DATABASE gymcore_test OWNER gymcore_migrator ENCODING 'UTF8' TEMPLATE template0 LOCALE 'C' LOCALE_PROVIDER icu ICU_LOCALE 'tr-TR';
    GRANT CONNECT ON DATABASE gymcore TO gymcore_runtime;

    \connect gymcore
    GRANT USAGE ON SCHEMA public TO gymcore_runtime;
    GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO gymcore_runtime;
    GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO gymcore_runtime;
    ALTER DEFAULT PRIVILEGES FOR ROLE gymcore_migrator IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO gymcore_runtime;
    ALTER DEFAULT PRIVILEGES FOR ROLE gymcore_migrator IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO gymcore_runtime;

   Migration komutunu çalıştırırken ConnectionStrings__GymCore migration rolünü, normal uygulama çalışırken runtime rolünü kullanmalıdır. Test bağlantısı gymcore_test veritabanının owner/migration rolünü kullanır.
5. Repo kökünde şu komutları sırayla çalıştırın:

    dotnet tool restore
    dotnet restore GymCore.sln
    dotnet ef database update --project src/GymCore.Infrastructure --startup-project src/GymCore.Presentation

Bu migration komutu yalnız gymcore veritabanını kabul eder. Entegrasyon testleri yalnız gymcore_test üzerinde çalışır. Bağlantı değişkenlerini doğrulamadan komutları çalıştırmayın.

## Derleme ve test

    dotnet build GymCore.sln -c Release --no-restore
    dotnet test tests/GymCore.UnitTests -c Release --no-restore
    dotnet test tests/GymCore.IntegrationTests -c Release --no-restore

Gün 4 doğrulamasında 54/54 birim testi ve 48/48 entegrasyon testi geçti. Ayrıntılar [TEST-RESULTS.md](docs/verification/TEST-RESULTS.md) dosyasındadır.

## Çalıştırma ve demo

Geçerli DevExpress lisansı ve ConnectionStrings__GymCore tanımlandıktan sonra:

    dotnet run --project src/GymCore.Presentation

Demo seed yalnız boş, kontrollü gymcore veritabanında ve iki açık onay bayrağıyla çalışır:

    dotnet run --project src/GymCore.Presentation -- --seed-demo --confirm-demo-only-data

Bu işlem tüm beş iş tablosunun boş olduğunu kontrol eder. Veritabanında kayıt varsa seed reddedilir. Gerçek salon verisini temizlemek için hiçbir komut kullanılmaz.

## Ekran görüntüleri ve teslimler

- [Gerçek uygulama ekran görüntüleri](docs/screenshots/)
- [T03 demo günlüğü](docs/verification/DEMO.md)
- [Proje raporu çalışma metni](docs/report/REPORT.md)
- [Sunum özeti](docs/report/SUNUM.md)
- [Sunum dosyası](docs/report/GymCore-AI-Sunum.pptx)

Raporun öğrenci numarası ve adı içeren teslim nüshası yerel kullanıcı klasöründe tutulur; GitHub’a kişisel tanımlayıcı eklenmemiştir.

## Sınırlar

İlk sürüm tek şubeli ve tek operatörlüdür. Kullanıcı girişi, roller, turnike ve çoklu şube kapsam dışıdır. Gemini API için kullanıcının kendi anahtarı gerekir. v1.0.0 yayımlanmamıştır; DevExpress lisans kapısı ve temiz WinForms uçtan uca doğrulaması tamamlanana kadar bu repo doğrulanmış release candidate olarak kalır.

## Repository

Public GitHub repository: https://github.com/Halit1elnehsen/GymCore-AI
