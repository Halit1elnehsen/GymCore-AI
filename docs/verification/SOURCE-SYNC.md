# Açık gri-mor kaynak sürümü: inceleme ve yayın

**Tarih:** 22.12.2026 · **Kapsam:** Yerelde bekleyen kodu gözden geçirme, eski ekranları arşivleme ve `main` eşitlemesi. Yeni ürün özelliği veya dağıtım paketi yok.

## İncelenen değişiklikler

- `ThemeManager.cs`: açık gri `#F5F6FA`, beyaz yüzey, mor `#604AE1`, ortak birincil/ikincil düğme durumları.
- `MainForm.cs`: güncel kabuk, başlık kısayolları, son 30 günlük veriden yoğun saat göstergesi. Yedi modül rotası korunur.
- `DashboardView.cs`: uyarlanabilir/kaydırılabilir kart yerleşimi, ziyaret/tahsilat grafikleri, Gemini kartı, yenileme ve son ziyaret listeleri, mevcut servis üzerinden hızlı giriş.
- `AnalyticsView.cs` ve `MemberView.cs`: başlıktaki mevcut işlemlere erişim sağlayan yöntemler.
- `DashboardDto.cs`, `EfStatisticsQuery.cs` ve iki test dosyası: son yedi günlük ziyaret serisi, son dört ziyaret, son 30 günde iki saatlik en yoğun pencere. Takvim Europe/Istanbul, sorgular salt okunur ve `AsNoTracking`; yeni migration yok.
- Kapanışta `CancellationTokenSource` iki kez kapatılıyordu. Yinelenen `Disposed` handler kaldırıldı; sahibi `Dispose(bool)` olarak kaldı. Canlı kapanış testi yapılmadı.

Katman kontrolünde Domain bağımsızdır, Application DevExpress/EF Core kullanmaz, Presentation veri işlemleri için Application servislerini kısa ömürlü DI scope içinde çağırır. Gemini'ye mevcut `AnalysisMetrics` allowlist'i gider; yeni ziyaret DTO'ları ve üye isimleri AI payload'una eklenmez. Gerçek `gymcore` veritabanında seed, yazma, migration veya silme yapılmadı.

## Bu oturumdaki doğrulama

| Kontrol | Sonuç ve sınır |
|---|---|
| `dotnet test tests/GymCore.UnitTests/GymCore.UnitTests.csproj -c Release --no-restore --verbosity minimal` | 61 geçti, 0 başarısız, 0 atlandı |
| `dotnet test tests/GymCore.IntegrationTests/GymCore.IntegrationTests.csproj -c Release --no-restore --verbosity minimal` | 49 geçti, 0 başarısız, 0 atlandı; fixture yalnız `gymcore_test` kabul eder |
| İlk paralel build denemesi | Ortak Domain `obj` DLL kilidi nedeniyle unit build başarısız oldu; komutlar sırayla tekrar çalışınca geçti |
| Kaynak diff / katman incelemesi | Yapıldı; tam UI derlemesi ve canlı UI testi yerine geçmez |
| C# Roslyn sözdizimi denetimi | Değişen 9 C# dosyası, 0 sözdizimi hatası; DevExpress assembly yüklenmedi. Semantik UI derlemesi değildir |
| Yayın dosyası taraması | 148 dosya; yerel gizli değer ve anahtar/private-key/feed örüntülerinde eşleşme yok; yasak vendor/binary dosya yok |
| Belge ve arşiv bütünlüğü | Markdown bağlantıları sağlam; 19 görüntü SHA-256 değeri eski Git dosyalarıyla aynı |
| Final PDF | Strict parser 30 sayfa; tüm sayfalar 95 DPI, değişen 3/13/30. sayfalar ayrıca 145 DPI render edilip görsel incelendi. Bozuk karakter veya eski UI görüntüsü yok |
| WinForms tam Release build / canlı Gemini / UI-DPI-klavye | Bu kaynak eşitlemesinde çalıştırılmadı |

## Açık bulgular ve teslim sınırları

- Sol menü grupları hâlâ açık ve `Enabled = false`: kullanıcı açma/kapama talebi uygulanmadı. Oklar kaldırılmadı.
- Güncel bütün form/modallerin yayımlanabilir ekran görüntüsü seti yok. Eski koyu tema görüntüleri güncel görünüm olarak kullanılmaz.
- 1280×720 ve %125 DPI birleşimi, klavye sırası, yeni başlık eylemlerinin iptal/tekrar tıklama davranışı ve kapanış düzeltmesi canlı UI'da doğrulanmadı.
- Yoğun saat hesabı ziyaret başlangıçlarını sayar; anlık doluluk ölçümü değildir. Büyük veri yük testi yapılmadı; 30 günlük zaman damgaları bellekte gruplanır.
- Uygulama içi PDF düğmesi/SaveFileDialog, Setup.exe, temiz kurulum, geçerli DevExpress geliştirme/dağıtım yetkisi ve v1.0.0 release açık kalır.
- Kaynak kodun inceleme sonrası GitHub'a aktarılması bu maddeleri PASS yapmaz.

## Yayın içeriği

Yalnız GymCore'a ait C# kaynakları, testler ve belgeler seçilir. DevExpress'e ait DLL/EXE/PDB/NuGet paketleri veya vendor kaynakları, lisans anahtarları/dosyaları, özel NuGet feed ayarları, gerçek üye kayıtları, DB dump'ları, çalışma logları ve ortam değişkeni değerleri gönderilmez. Paket adları/sürüm referansları mevcut proje dosyalarında kalır. `tmp/`, `bin/`, `obj/` ve `TestResults/` izlenmez. Kaynak yayını DevExpress dağıtım izni olarak yorumlanmaz.

[Eski T03 görüntü arşivi](../screenshots/archive/2026-12-13-black-orange/) dosya hash'lerini içerir. [Final rapor](../report/GymCore_AI_Final_Raporu_2026-12-22.pdf) eski UI görüntülerini içermez ve 30. sayfasındaki kaynak eşitleme eki güncel sınırları belirtir.

Kaynak yayını: [`ca10a85`](https://github.com/Halit1elnehsen/GymCore-AI/commit/ca10a85ad3ff744aa11b8a49f34bae272cd1da41). Push sonrası README, mor tema kaynağı, final PDF ve arşiv README GitHub üzerinden okunup yerel blob SHA değerleriyle doğrulandı.
