# Günlük arayüzün canlı kontrolleri

Standard ve Demo aynı MainForm, menü ve detay kaynaklarını kullanır. Yazma kontrolleri ayrı sentetik şemalarda yapıldı.

| Ekran | Ana eylemler | İşlemler veya detaylar |
|---|---|---|
| Üyeler | Yeni üye, Üye detayları, Düzenle, İşlemler | Duruma göre Aktifleştir/Pasife al, Sil. Detayda Yeni üyelik ve geçmiş sekmeleri |
| Paketler | Yeni paket, Düzenle, İşlemler | Pasife al, Sil. Pasif pakette açıklama |
| Üyelikler | Yeni üyelik, Üyeliği yenile, Ödeme al, İşlemler | Üyelik detayları, Dondur/Kaldır, koşullu İptal |
| Ödemeler | Ödeme al, Ödeme detayları | Seçili sözleşmenin ödeme/dondurma geçmişi |
| Dashboard | Haftalık giriş, Aylık gelir, Üyeliği yenile, Hızlı giriş | Veritabanından güncel ölçümler |
| Giriş/Çıkış | Giriş yap, Çıkış yap | Geçerli/donmuş üyelik denetimleri |
| AI Asistan | Analiz oluştur | Gerçek Gemini yanıtı, yoğunluk açıklaması |
| Ortak | PDF raporu, menü seçenekleri, Kaydet/Vazgeç/Kapat | Onay ve işlem açıklamaları |

Bağımsız Yenile ve Ara düğmesi yoktur. Ad yazılınca arama çalışır. İşlemlerden ve ekran seçiminden sonra liste güncellenir.

## Kanıt dosyaları

- [Demo işlem akışı](button-checks/demo.json) ve [Standard işlem akışı](button-checks/standard.json) her biri 86 doğrulanmış eylem içerir. Bu iki kayıtta AI bilinçli olarak ayrı tutuldu, AiVerified=false ve AiSkipped=true.
- [Demo AI](button-checks/demo-ai.json) ve [Standard AI](button-checks/standard-ai.json) gerçek yanıtı ayrı doğrular. İkisinde de Passed=true ve AiVerified=true.
- [Demo detayları](button-checks/demo-details.json) ve [Standard detayları](button-checks/standard-details.json) Kapat düğmesi, sekmeler ve pasif üyedeki satış açıklamasını ayrıca doğrular.

Bir AI denemesinde hizmet yoğunluğu hatası görüldü. Başarısız çalıştırma güncel başarılı kayıt olarak kullanılmadı. Daha sonraki gerçek çağrılar iki modda da başarılı oldu.
