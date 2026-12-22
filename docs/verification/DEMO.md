# GymCore AI — Gün 3 demo ve kabul günlüğü

13 Aralık 2026 · T03.1–T03.4 · DevExpress WinForms · PostgreSQL · Gemini Developer API

## Veriyi koruma

Uygulama başlangıçta otomatik kayıt eklemez. Yalnızca bilinçli olarak hazırlanmış boş bir demo veritabanında kullanılacak komut aşağıdadır.

```powershell
.\src\GymCore.Presentation\bin\Debug\net10.0-windows\GymCore.Presentation.exe --seed-demo --confirm-demo-only-data
```

İki bayrak birlikte gerekir. İstenen ve açılan veritabanı adı `gymcore` olmalıdır. Beş tablonun doluluk kontrolü ile eklemeler aynı işlemde gerçekleşir. PostgreSQL tablo kilitleri kontrol ile ekleme arasına başka bir yazma işleminin girmesini engeller. Tek bir kayıt bile varsa yükleme reddedilir. Hata olursa işlem geri alınır.

Senaryo iletişim bilgisi bulunmayan üç örnek üye ve üç paket oluşturur. Bugün başlayan iki satıştan biri kısmi ödemeli, diğeri yedi günlüktür. Üçüncü üyelik üç gün sonra başlar. İki ödeme ve kapanmış bir ziyaret vardır. Geçmişe satış yapılmaz.

### Otomatik tekrar kontrolü

```powershell
dotnet test tests/GymCore.IntegrationTests --no-build --no-restore --filter FullyQualifiedName~DemoSeedTests
```

`DemoSeedTests` yalnızca `gymcore_test` üzerinde çalışır. Kendi oluşturduğu benzersiz PostgreSQL şemasını, etkin veritabanını ve arama yolunu doğrular. Üretim kodunun ad korumasını değiştirmeden yalnız testte sorgu sonucundaki adı eşler. Gerçek sayımlar, kayıtlar, işlem, kilitler ve dashboard sorguları kullanılır. İlk yüklemeden sonraki satır sayıları sırasıyla 3, 3, 3, 2 ve 1 oldu. İkinci çalıştırma reddedildi. Beş tablonun tüm satırları ve gösterge sonuçları aynı kaldı. Test yalnızca kendi şemasını temizledi.

## Arayüzde uçtan uca doğrulama

Bu kontrol yükleyici testinden ayrıdır. Dolu `gymcore` üzerinde işlem yapılmadı. Depo dışındaki yerel test başlatıcısı, gerçek derlenmiş `MainForm` formunu ve üretim servislerini ayrı bir `gymcore_test` şemasıyla çalıştırdı. Normal başlangıçtaki veritabanı koruması değiştirilmedi. Test başlatıcısı yalnız pencere ölçüsü, odak sırası, HTTP durumu ve sürelerini kaydetti. İlk kullanımda beş tablo da boştu. Yeniden açma ve karşılaştırma için bu yalıtılmış şema yerel olarak saklandı.

1. Uygulama servisleriyle **Demo Örnek**, yedi günlük paket ve 1.234,56 ₺ tutarında satış oluşturuldu. İlk tahsilat 234,56 ₺ oldu. İlk bakiyenin 1.000,00 ₺ olduğu kontrol edildi.
2. Üyeler ekranında **Demo Çınar** oluşturuldu. Telefon ve e-posta boş bırakıldı. Paket formunda **Demo 30 Gün** için `1.234,56` yazıldı. Kayıt formu ve liste aynı tutarı gösterdi.
3. [Üyelik satışı](../screenshots/archive/2026-12-13-black-orange/t03-sale.jpg) 13.12.2026 başlangıcıyla kaydedildi. Son geçerli gün 11.01.2027 oldu.
4. Türkçe onay kutusunda 734,56 ₺ tutarında tek nakit ödeme kaydedildi. Açık onay varken tekrar tetiklemenin ikinci bir onay açmadığı kontrol edildi. Kalan tutar 500,00 ₺ oldu.
5. Ödenmemiş bakiyesi olan geçerli üye için giriş ve çıkış yapıldı. Ziyaret kapandı. Ödeme ve ziyaret saatleri İstanbul saatinde gösterildi.
6. Genel Bakış yeniden açıldı. İki aktif üye, yedi gün içinde bitecek bir üyelik, 969,12 ₺ tahsilat ve bir giriş görüldü. Uygulama yeniden açıldıktan sonra da aynı değerler okundu.
7. AI Asistan'da son 30 gün seçiliydi. Dönemde iki yeni üyelik, bir ziyaret ve 969,12 ₺ tahsilat vardı. Bugünkü açık bakiye 1.500,00 ₺ idi. Gerçek analizden önce ve sonra PostgreSQL sayımları iki üye, iki paket, iki üyelik, iki ödeme ve bir kapalı ziyaret olarak kaldı. Tahsilat ile bakiye uygulamadan bağımsız SQL toplamlarıyla eşleşti.

## Görsel ve klavye kontrolleri

Ölçek değiştirilmedi. WinForms `DeviceDpi=120` değeri %125 ölçeğe karşılık geldi. Yakalama aracı mantıksal piksel kullanır. 1280×720 pencereler 1024×576, 1440×900 pencereler 1152×720 piksel olarak kaydedildi. Görüntüler yeniden boyutlandırılmadı. Analiz açıkken pencere köşesinden sürükleyerek 1440×900'den 1280×720'ye geçildi.

| Görünüm | 1280×720 | 1440×900 | Görsel sıraya göre klavye odağı |
| --- | --- | --- | --- |
| Genel Bakış | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-dashboard.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-dashboard.jpg) | Menü → Yenile → yaklaşan üyelikler → son üyelikler |
| Üyeler | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-members.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-members.jpg) | Yeni üye → düzenleme ve durum işlemleri → sil → yenile → arama → filtre → liste |
| Paketler | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-plans.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-plans.jpg) | Yeni paket → düzenleme ve durum işlemleri → sil → yenile → filtre → liste |
| Üyelikler | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-memberships.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-memberships.jpg) | Satış → üyeliği yenile → etkinse iptal → listeyi yenile → filtre → liste |
| Ödemeler | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-payments.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-payments.jpg) | Üyelik → tutar → yöntem → kaydet → yenile → liste |
| Giriş / Çıkış | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-attendance.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-attendance.jpg) | Üye → etkin giriş veya çıkış → yenile → filtre → liste |
| AI Asistan | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-gemini.jpg) | [Görüntü](../screenshots/archive/2026-12-13-black-orange/t03-normal-gemini.jpg) | Başlangıç → bitiş → analiz → sonuç. İstek sürerken iptal etkinleşir. |

Görünür ve etkin alanların sırası form üzerinde denetlendi. Tab, Shift+Tab, yön ve Enter tuşlarıyla geçişler ve kayıt işlemleri sınandı. Üye formu ad, telefon, e-posta sırasını izledi. Paket formunda ad, gün ve fiyat seçildi. Satışta üye, paket ve başlangıç tarihi geçildi. Bu üç formda veri girişinden sonra Kaydet ve İptal sıralanır. Silme işlemi yapılmadı.

## Gemini gözlemleri

[İlk ölçümdeki görünüm](../screenshots/archive/2026-12-13-black-orange/t03-baseline.jpg) ve [zaman aşımı](../screenshots/archive/2026-12-13-black-orange/t03-timeout.jpg) geçmiş denemelerdir. Başarılı son doğrulama [güncel varsayılan modelin ekranındadır](../screenshots/archive/2026-12-13-black-orange/t03-default-gemini.jpg). [Önizleme](../screenshots/archive/2026-12-13-black-orange/t03-normal-preview.jpg) PostgreSQL verisinden hesaplanır. Model yanıtı veritabanına yazılmaz. HTTP süreleri, model seçimi ve önceki 503 yanıtlarının incelemesi [ilerleme günlüğündedir](PROGRESS.md).

## 22.12.2026 — Son teslim için canlı demo senaryosu

Bu bölüm, `docs/report/SUNUM.md` içindeki 6 dakikalık canlı demo akışını tekrarlar. Henüz çalıştırılmış bir demo değildir. Önce DevExpress için üniversite/DevExpress’ten bu proje kapsamında yazılı ücretsiz geliştirme ve dağıtım izni alınması, sonra güncel app Release build’inin test edilmesi gerekir.

- Gerçek `gymcore` DB’si kullanılmayacak; ayrı boş ve sentetik demo ortamı hazırlanacak.
- Senaryo sırası: Dashboard → sentetik üye/paket → üyelik satışı/snapshot → kısmi ödeme/kalan borç → borçlu ama üyeliği geçerli üyede giriş-çıkış → dashboard yenileme → toplu metrik önizleme ve gerçek Gemini → UI PDF eylemi yalnız izinli build’de.
- `GEMINI_API_KEY` ekranda/terminalde gösterilmeyecek; kişisel üye veya ödeme satırı AI çağrısına gönderilmeyecek.
- Her adım öncesi/sonrası aynı demo DB’de expected value kontrol edilecek. Temizleme yalnız o geçici DB için ve kullanıcı/öğretmen onayı olan yönergeyle yapılacak.
- İzin veya son build yoksa bu adımlar “canlı demo geçti” diye kaydedilmeyecek. Şu anki yedek anlatım, gerçek aggregate PDF örneği ve otomatik test raporudur; bunlar canlı UI demosunun yerine geçmez.
