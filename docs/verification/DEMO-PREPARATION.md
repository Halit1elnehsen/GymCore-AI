# Yalıtılmış demo hazırlığı — 27.12.2026

Kullanıcı bu oturumda geçerli DevExpress yetkisinin bulunmadığını doğruladı ve bağımsız hazırlıklara devam edilmesini seçti. Presentation kaynakları/çalışan arayüz değiştirilmedi. Mor-beyaz tema ve resmî logo korundu. GUI iyileştirme/canlı testleri tamamlanmadı.

## Doğrulanmış bağımsız sonuçlar

| Kontrol | Gerçek sonuç |
|---|---|
| Ayrı veritabanı | `gymcore_demo`, UTF8, ICU tr-TR; yeni DB. `gymcore` veya `gymcore_test` kopyalanmadı/sıfırlanmadı |
| İlk seed | 15 kişi, 3 paket, 15 üyelik, 15 ödeme, 13 ziyaret; iletişim bilgisi yok; tamamı sentetik |
| Seed sonrasındaki Dashboard sorgusu | 11 aktif üye, 3 yaklaşan bitiş, aylık 18900 TRY tahsilat, bugün 2 giriş, son yedi gün 11 ziyaret |
| Tekrar seed | `Created=false`; beş iş tablosunun satır içerik hash'leri önce/sonra aynı |
| Birim testleri | 74/74 PASS, 0 başarısız/atlanan; yeni demo kapsamı 13 test |
| Yeni demo entegrasyon testleri | 5/5 PASS, 0 başarısız/atlanan; yalnız `gymcore_demo` içindeki denemeye özel şemalar |
| Servis iş akışı | Yeni kişi/paket, seçili ID'ye satış, kısmi ödeme, borçlu aktif üyede giriş-çıkış, Dashboard yeni değerleri, paket düzenlemede snapshot ve geçmişte silme koruması PASS |
| Gerçek Gemini adaptörü | Demo toplu ölçüleriyle gerçek, şema doğrulamasından geçen cevap; 3104 ms; 3 bulgu/3 öneri. UI testi değildir |
| Gerçek PDF hizmeti | Demo DB'den salt-okunur metrik PDF üretildi: 45838 bayt. UI düğmesi testi değildir |
| Korunan veritabanları | Hazırlık öncesi/sonrası `gymcore` ve `gymcore_test` beş iş tablosunun sayı/içerik hash'leri aynı; bu ikisine yazma/seed/migration yapılmadı |

İlk demo tarih testi üyelik başlangıcından önceki bir ziyareti yakaladı (2 test FAIL); senaryoda ziyaret yaşı üyelik yaşına sınırlandı, sonra 13/13 yeni test ve 74/74 tam birim koşusu PASS oldu. İlk entegrasyon koşusundaki EF1002 statik uyarısı testin sabit allowlist sorgusunun açık DbCommand kullanmasıyla kaldırıldı; beş demo testi tekrar PASS oldu. Başarısız denemeler gizlenmedi.

Eski `gymcore_test` entegrasyon paketindeki 49 test bu oturumda yeniden çalıştırılmadı; mevcut test DB'sine yazılmaması tercih edildi. Önceki 49/49 tarihi kanıtı yeni koşu diye sunulmaz. Yeni beş test ayrı demo bağlantısı/fixture'ı kullanır; eski PostgresFixture değişmedi.

Son tekrar: DevExpress içermeyen hazırlık CLI Release derlemesi 0 uyarı/0 hata; 74 birim ve beş demo DB testi yeniden PASS. Tüm hazırlık/yeni testler sonrasında iki korunan DB ve public demo satır hash'leri tekrar aynı bulundu. Kaynak/belge/çıktı taramasında 170 dosyada gizli değer/anahtar/özel feed veya yasak dağıtım dosyası eşleşmesi yok; Markdown bağlantıları sağlam. Statik `git diff --check` temiz. Brainstorming skill'inin bağımsız builder-check incelemesi tasarım için ek kullanıcı kararı gerektiren önemli soru bulmadı; bu kod/runtime bağımsız incelemesi değildir.

## Yeniden üretim komutları

PDF için var olmayan yeni bir dosya adı seçilmelidir; araç eski çıktının üzerine yazmaz.

```powershell
dotnet test tests/GymCore.UnitTests/GymCore.UnitTests.csproj -c Release --no-restore --verbosity minimal
dotnet test tests/GymCore.IntegrationTests/GymCore.IntegrationTests.csproj -c Release --no-restore --filter FullyQualifiedName~PresentationDemoIntegrationTests --verbosity minimal
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release -- prepare --save-user-setting
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release --no-build -- prepare
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release --no-build -- pdf docs/report/examples/GymCore_Demo_Toplu_Rapor_2026-12-27.pdf
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release --no-build -- ai
```

Bağlantı ve anahtar değerleri yazdırılmadı. `.NET` hazırlık aracı GitHub'da kaynak olarak yer alır; EXE/DLL/obj/bin ve makineye özel kısayollar yüklenmez. [Kullanım ve korumalar](../../tools/GymCore.Demo/README.md).

Demo PDF'si strict parser ile 1 sayfa açıldı; 150 DPI render edilip Türkçe metin ve tutarlar görsel incelendi. Final akademik PDF 32 sayfa; tüm sayfalar 90 DPI, değişen 3/31/32. sayfalar ayrıca 145 DPI render edilip incelendi. İçindekiler ek sayfaları doğru gösterir; bozuk karakter yok. Ek I gerçek demo PDF'sinin önizlemesidir, uygulama ekranı değildir. Kısayol dosyası ASCII `GymCore AI Demo Hazirlik.lnk` adıyla kaydedildi; komut/ikon hedefi tekrar okundu. İlk Türkçe dosya adı Windows COM tarafından kaydedilemedi; sistem dili değiştirilmeden ASCII ad kullanıldı.

## Açık kalanlar

- [UX düğme/olay incelemesinde](UX-WORKFLOW-AUDIT.md) menü grupları, yinelenen başlık/kısayollar, pasiflik nedenleri, seçili kişiden satış, genel yenileme ve PDF UI bağlantısı için bulgular var; bunlar henüz düzeltilmedi.
- Yapılandırılmış `gymcore` içinde Ayham eşleşmesi bulunmadı. Gerçek bir kişi varsayılmadı; geçmişi değiştirilmedi. Aynı isimli iki sentetik kişinin farklı ID'leri servis testinde doğru ayrıldı.
- Güncel DevExpress tam Release, canlı bütün form/düğme/klavye/DPI, gerçek ekran görüntüleri yapılmadı. Yeni GUI ekranı veya sahte AI sonucu üretilmedi.
- Masaüstü **Demo Hazirlik** kısayolu komut aracıdır. Hazır Dashboard açan gerçek GUI kısayolu, `--demo` başlangıcı ve uygulamadaki demo banner'ı uygulanmadı.
- Setup.exe/temiz kurulum/v1.0.0 ve DevExpress yetki kapıları açık; proje kapanmış sayılmaz.

## Hocaya sunum için hazırlanan veri akışı

Kaynak ve kanıt yayını: [`c89b29d`](https://github.com/Halit1elnehsen/GymCore-AI/commit/c89b29dd6e899e9b947953221dab8f4a9a6943d2). Push sonrasında README, CLI ve iki PDF GitHub üzerinden okunup yerel blob hash'leriyle doğrulandı. GUI uygulaması veya Setup yayımlanmadı.

Yetkili GUI build'i sonrasında demo bağlantısı ve görünür demo etiketiyle başlat; Dashboard hazır verilerini göster; aktif üyelik/borç, geçmiş üyelik ve kısmi ödeme örneklerini ayrı ID'lerle aç; borçlu aktif üyede giriş-çıkış yap; yeni toplu ölçüleri yenile; Gemini'ye gönderilen alanları göster; gerçek AI analizini ve PDF çıktısını aç. Bugünkü servis testi bu akışı arayüzden yapılmış saymaz. Yeni kişi/veri girişi yapmadan mevcut sentetik kayıtlar üzerinden anlatım mümkündür; UI kısayolu ve akış kabulü ayrıca tamamlanacak.
