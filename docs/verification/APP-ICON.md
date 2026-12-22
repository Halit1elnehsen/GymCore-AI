# GymCore AI resmî uygulama simgesi

**Tarih:** 22.12.2026. Kullanıcı `GymCore-AI.ico` dosyasını resmî logo olarak verdi ve kaynak/kısayol/uygulama/gelecek Setup ikon bağlantısını, commit ve push işlemlerini açıkça istedi. Bu çalışma mevcut arayüzün yerleşimini, paletini veya iş mantığını değiştirmez.

## Tek kaynak

- Proje varlığı: `src/GymCore.Presentation/Resources/GymCore-AI.ico`.
- Dosya kullanıcının verdiği orijinalle birebir aynıdır: 156090 bayt; SHA-256 `e2e09ae109f6cd31c16f1a6896c7e561b7cc782f5a51cba805be74b1c0b358a8`.
- Geçerli ICO başlığı: reserved 0, type 1, 7 kare. Boyutlar 16, 24, 32, 48, 64, 128 ve 256 piksel; tüm kareler çözümlendi, dosya sınırları doğrulandı. Görsel değiştirilmedi.
- `build/GymCore.Branding.props` ortak yolu tanımlar. Presentation projesinin `ApplicationIcon` özelliği bu yolu kullanır ve aynı dosya `GymCore.Presentation.Resources.GymCore-AI.ico` adıyla assembly'ye gömülür.
- `ApplicationBranding.Apply(Form)` gömülü ikondan her form için ayrı bir kopya oluşturur, `Icon`/`ShowIcon` ayarlar ve kopyayı form kapanırken kapatır. `ThemeManager.ApplyForm` bu yardımcıyı çağırır; ana pencere ve mevcut üç düzenleme/satış penceresinin ortak noktası korunur. Sabit dialog kenarlığında Windows ikon göstermeyebilir; bu iş kapsamında pencere kenarlığı değiştirilmedi.

## Doğrulama ve sınırlar

| Yüzey | Yapılan kontrol | Gerçek GymCore durumu |
|---|---|---|
| Masaüstü kısayolu | Mevcut `GymCore AI.lnk` IconLocation proje ICO dosyasına ayarlandı ve COM ile tekrar okundu; exe hedefi/çalışma dizini korunur | Kısayol dosyası güncel; Explorer görünümü ekran görüntüsüyle ölçülmedi |
| EXE dosyası | `dotnet msbuild src/GymCore.Presentation/GymCore.Presentation.csproj -getProperty:ApplicationIcon,GymCoreIconPath -getItem:EmbeddedResource` aynı yolu ve doğru LogicalName'i verdi; build/restore yapılmadı | Derleme yapılandırması hazır; mevcut GymCore exe'si yeniden üretilmedi |
| EXE ikon kaynakları | DevExpress içermeyen geçici .NET 10 Windows Forms probe'u ortak props/ICO dosyasını kullandı. PE kaynaklarında 7 `RT_ICON` karesi ve 1/7-kareli `RT_GROUP_ICON`; her karenin ham hash'i orijinal ICO ile eşleşti | Bu, ayrı doğrulama EXE'sidir; GymCore build kanıtı değildir |
| Başlık ve görev çubuğu | Probe gerçek üretim `ApplicationBranding.cs` dosyasını link ederek derledi. İki standart Form'da Icon, ShowIcon, ShowInTaskbar ve `WM_GETICON` büyük/küçük handle'ları doğrulandı; tekrar Dispose hatasız | .NET ortak kodu çalıştırıldı; DevExpress/GymCore canlı görünümü doğrulanmadı |
| Setup ve Yüklü Uygulamalar | `packaging/windows/GymCore.Branding.wxi` aynı ICO yolunu tanımlar; `GymCore.MsiBranding.wxi` Icon/ARPPRODUCTICON bağlantısı sağlar. XML ve yol/kimlik tutarlılığı kontrol edildi | Tam WiX/Burn projesi henüz yok; Setup.exe derlemesi/kurulumu ve kısayol görünümü test edilmedi |

Geçici probe komutu repo kökünden: `dotnet run --project ../../tmp/app-branding-2026-12-22/BrandingProbe/BrandingProbe.csproj -c Release -- <projedeki-ICO-tam-yolu>`. Probe aynı `ApplicationBranding.cs` ve `GymCore.Branding.props` dosyalarını linkler; DevExpress referansı yoktur. Bu yerel doğrulama aracı dağıtılmadı, çalışması veritabanı/Gemini/Windows bölge veya görüntü ayarlarına dokunmadı.

Paketleme için kaynak include'ları ve gelecekteki `Bundle.IconSourceFile` kullanım sözleşmesi [packaging/windows/README.md](../../packaging/windows/README.md) içindedir. Bu hazırlık gerçek Setup.exe üretildi veya test edildi anlamına gelmez. Uygulama tam derlemesi, gerçek başlık/görev çubuğu kontrolü ve dağıtım için mevcut DevExpress yetki kapısı açıktır.

## Yayın

Yalnız kullanıcının verdiği ICO, GymCore kaynak/config dosyaları ve açıklamalar yayımlanır. Windows `.lnk` dosyası makineye özgü olduğu için Git'e girmez. Probe EXE/DLL/obj/bin, DevExpress dosyaları, lisans/özel feed veya gizli bilgiler yayımlanmaz. Paketleme aracı kurulmadı; veritabanı veya uygulamanın mevcut derleme dosyaları değiştirilmedi.

Son yayın taramasında 155 kaynak/belge/varlık dosyası kontrol edildi: gizli değer/anahtar/özel feed eşleşmesi, yasak vendor/binary dosyası veya kırık Markdown bağlantısı yok. Değişen iki C# dosyası Roslyn parser ile 0 sözdizimi hatası verdi; `git diff --check` temiz. Bunlar güncel GymCore tam derlemesi değildir. Bu simge görevinde core/DB kodu değişmediği için önceki 61/49 testi yeni bir koşu olarak tekrarlanmış gösterilmez.

Kaynak yayını: [`b104a82`](https://github.com/Halit1elnehsen/GymCore-AI/commit/b104a82e69923671780cabad4a9937fe6f8bdd52). `git push origin main` başarılı. GitHub connector üzerinden ICO, Presentation csproj ve ortak ikon kodu `main` dalından tekrar okundu; uzak blob SHA değerleri yerel `git hash-object` sonuçlarıyla birebir eşleşti. Bu doğrulama mevcut GymCore EXE veya Setup.exe derleme/kurulum testi anlamına gelmez.

## Teknik kaynaklar

- [Microsoft: Form.Icon](https://learn.microsoft.com/dotnet/api/System.Windows.Forms.Form.Icon) — başlık ve görev çubuğu simgesi; sabit dialog sınırı.
- [Microsoft: C# Win32Icon](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/resources#win32icon) — EXE ikon kaynağı.
- [WiX: Bundle.IconSourceFile](https://docs.firegiant.com/wix/schema/wxs/bundle/) ve [Icon](https://docs.firegiant.com/wix/schema/wxs/icon/) — gelecek kurulum bağlantısı.
