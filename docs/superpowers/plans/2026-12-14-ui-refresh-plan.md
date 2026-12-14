# GymCore AI açık tema yenileme planı

**Durum:** Kullanıcı onaylı uygulama planı
**Kapsam:** Yalnızca mevcut DevExpress WinForms arayüzünün görsel yenilemesi.

## Tasarım kararı

`Office2019White` DevExpress skin'i temel alınır. Çalışma zemini açık mavi-gri; paneller beyaz; metinler lacivert/gri; birincil eylemler ve seçili menü mavi olur. Kartlar için ince sınırlar, tutarlı iç boşluk ve mevcut Segoe UI yazı ailesi kullanılır. Arayüzün gerçek bilgisi PostgreSQL'den gelen mevcut DTO'lara dayanır.

## Sıralı adımlar

1. `ThemeManager.cs`: ortak paleti, açık DevExpress skin'ini, beyaz grid satırlarını, mavi seçili satırları ve düğme durumlarını tanımla.
2. `MainForm.cs` ve `Strings.resx`: açık sidebar/header, okunaklı grup ve menü durumları, normal başlık biçimi; yönlendirme ve sayfa yaşam döngüsünü koru.
3. `DashboardView.cs`: mevcut dashboard DTO'sunu kullanarak beyaz metrik/panel yüzeyleri, mavi grafikler, kenarlıklar ve boşlukları uygula; sorgu ve veri alanlarını değiştirme.
4. `docs/verification/UI-REFRESH.md` ve tasarım kaydı: kapsam, palet, derleme/test/elle görsel kontrol sonuçlarını kaydet.
5. Derle, birim ve entegrasyon paketlerini çalıştır, uygulamayı PostgreSQL ile aç, tüm gezinme modüllerinin renk ve okunabilirliğini gözle incele; `git diff` ve gizli bilgi taraması yap. Yalnızca doğrulanmış UI değişikliklerini commit et ve `main` dalına gönder.

## Sınırlar

PostgreSQL şeması, migration'lar, gerçek kayıtlar, servis/API sözleşmeleri, uygulama modülleri ve ürün kapsamı değişmeyecek. Seed, silme ve yazma akışı çalıştırılmayacak. DevExpress değerlendirme bildirimi görünür kalacak; lisansla ilgili release kararı bu planın dışında.
