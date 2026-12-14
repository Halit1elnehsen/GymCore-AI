# GymCore AI UI yenileme önerisi

**Durum:** Kullanıcı tarafından onaylandı
**Tarih:** 14.12.2026

## Amaç

`outputs/Ironpulse.html` içindeki modern yönetim paneli düzenini GymCore AI'nin gerçek Windows masaüstü uygulamasına taşımak. Sonuç DevExpress WinForms ekranı olacak; HTML prototipi veritabanı istemcisine dönüştürülmeyecek.

## Korunacak sözleşmeler

- Onaylı Clean Architecture, DevExpress WinForms ve PostgreSQL + EF Core/Npgsql korunur.
- Eski Sport Black & Orange paleti bırakılır. GymCore AI masaüstü uygulamasında beyaz yüzeyler, açık mavi-gri çalışma zemini, lacivert metin ve güven veren mavi eylem rengi kullanılır.
- Mevcut Application servisleri, PostgreSQL sorguları, CRUD akışları, iş kuralları, testler ve demo-veri koruması değiştirilmez; arayüz bu servislerden aldığı gerçek DTO'ları gösterir.
- Yeni işlev, yeni tablo, şema değişikliği, migration, demo seed veya gerçek veriyi değiştiren işlem eklenmez.

## Önerilen arayüz

Kullanıcı 14.12.2026 tarihinde açıkça bu arayüzün GymCore AI'nin arayüzü olmasını ve turuncu-siyah temanın kaldırılmasını istedi. DevExpress `XtraForm`, `AccordionControl`, `GridControl` ve `ChartControl` ile referans tasarımın bilgi hiyerarşisi uyarlanır: beyaz daraltılabilir kenar çubuğu, açık çalışma zemini, mavi seçili gezinme/eylem durumları, KPI kartları, grafikler ve veri tabloları. Ekranlar mevcut üyeler, paketler, üyelikler, ödemeler, giriş-çıkış ve analiz servislerine bağlı kalır. Küçük ekran ve %125 DPI düzeni korunur.

## PostgreSQL bağlantı koşulu

Uygulamanın mevcut başlangıç kodu `ConnectionStrings__GymCore` ortam değişkenini bekliyor. Bu oturumda PostgreSQL 18 servisi çalışıyor ve `localhost:5432` bağlantı kabul ediyor; `ConnectionStrings__GymCoreTest` tanımlı, uygulamanın kullandığı `ConnectionStrings__GymCore` ise tanımlı değil. Test veritabanını üretim bağlantısı yerine kullanmayacağız. Uygulama bağlantısı yerel ortam değişkeni olarak ayarlandıktan sonra yalnızca bağlantı ve okuma doğrulanacak; gerçek veritabanına migration/seed/silme çalıştırılmayacak.

## Kabul yaklaşımı

UI işi onaylandıktan sonra önce mevcut uygulama ve mevcut testler başlangıç kontrolünden geçirilir; ardından ekran DevExpress kullanılarak güncellenir. Build, birim/entegrasyon testleri, `git diff` ve mümkünse güvenli salt-okunur canlı PostgreSQL kontrolü raporlanır. DevExpress DX1000 deneme lisansı uyarısı ayrıca görünür tutulur.
