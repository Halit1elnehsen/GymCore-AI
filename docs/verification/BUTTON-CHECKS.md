# Canlı düğme kontrolleri

29 Aralık, Standard ve Demo ortak Windows Forms UI. Yerel çalışma saatini kullanan ayrı sentetik şemalarda denendi. JSON kayıtları beklenen pencere, açıklama ve veri sonucunun doğrulanmasından sonra eylemi listeler. Gerçek salon kayıtlarında satış veya ödeme denemesi yapılmadı.

| Ekran | Canlı doğrulanan düğmeler |
|---|---|
| Genel Bakış | Haftalık giriş, Aylık gelir, Üyeliği yenile, Hızlı giriş, Yenile |
| Üyeler | Ara, Yeni üye, Düzenle, Üyelik başlat, Pasife al, Aktifleştir, Sil, Tümü/Aktif/Pasif, Yenile |
| Paketler | Yeni paket, Düzenle, Pasife al, Sil, Yenile |
| Üyelikler | Yeni satış, Üyeliği yenile, Dondur, Dondurmayı kaldır, Dondurma geçmişi, İptal et, Ödeme al, Ödeme geçmişi, Yenile |
| Ödemeler | Ödeme al, Ödeme geçmişi, Yenile |
| Giriş/Çıkış | Giriş yap, Çıkış yap, Yenile |
| AI Asistan | Analiz oluştur, Yenile |
| Ortak | Sol menünün yedi seçeneği, PDF raporu, formlardaki Kaydet/Vazgeç, onay pencereleri |

Sıfır ödeme, sıfır bakiye, iptal edilmiş üyelik, seçimsiz işlem, açık ziyaret, boş dondurma nedeni, mevcut dondurma ve tarih çakışması açıklamaları kontrol edildi. Dondurulmuş üyeye giriş reddedildi. Erken kaldırma sonrası giriş/çıkış ve geçmişin korunması doğrulandı. Kısmi nakit ve tam kart tahsilatı sonrası Dashboard toplamı 21.900 TL oldu.

[Demo eylemleri](button-checks/demo.json) ve [Standard eylemleri](button-checks/standard.json).

Son üye durumu kontrolünde her modda 91 eylem geçti. Aktifleştirme, arama ve durum filtresinin kesişimi, silmeyi reddetme ve geçmişi olan üyeyi silme engeli doğrulandı.
