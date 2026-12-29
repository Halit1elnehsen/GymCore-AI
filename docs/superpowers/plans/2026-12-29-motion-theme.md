# Görsel geri bildirim ve gece modu

Kullanıcı isteği mevcut ortak WinForms arayüzünün iyileştirilmesidir. Veri ve iş kuralları değişmez.

- [x] Theme.cs ortak gündüz/gece renklerini, yerel kullanıcı tercihini ve kontrol stillerini yönetir. Menüde tek tema düğmesi bulunur. Mevcut ekran ve açık detaylar aynı paleti kullanır.
- [x] Motion.cs bağımsız, dispose edilen WinForms timer ile AI bekleme halkası ve 180 ms sayfa belirme efektini sağlar. Windows animasyon tercihi kapalıysa hareket durur. Yapay API gecikmesi yoktur.
- [x] Analiz boyunca düğme/tarih alanları pasiftir, mevcut yanıt korunur, başarı/hata/iptalde gösterge kapanır. Süre ve açıklama görünür.
- [x] Release, birim/entegrasyon ve yalıtılmış canlı iki-mod kontrolleri. Açık/koyu ekran, tablo, detay, menü ve gerçek AI bekleme/sonuç durumları doğrulanır.
- [x] Doğrulanmış kurulum, kısayol ve ekran kanıtlarını güncelle. Yalnız alternatif dalı yayımla.

Kaynaklar MainForm.cs, Workflows.cs, Dashboard.cs, Details.cs ve OperationMenus.cs. Testler tests/GymCore.WinFormsSmoke/Program.cs içinde mevcut sentetik şema korumalarını kullanır. İstisna sonrası düğmenin tekrar etkinleşmesi, tekrar tıklama, hızlı navigasyon, okunabilir kontrast ve timer/bitmap temizliği inceleme odağıdır.
