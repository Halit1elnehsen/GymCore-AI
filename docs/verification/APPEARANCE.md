# Gece modu ve analiz bekleme durumu

Gündüz mor-beyaz tasarım korunur. Sol menüde Gece modu/Gündüz modu seçimi vardır. Tercih yalnız yerel kullanıcı profilinde GymCore/appearance.txt içine yazılır. Standard ve Demo ortak MainForm kullanır.

AI çağrısında yuvarlak gösterge, geçen süre ve açıklama görünür. Düğme ve tarihler istek boyunca kilitlidir. Önceki sonuç saklanır. finally bloğu başarı/hata/iptalde göstergeyi kapatır ve kontrolleri açar. Sonuç geciktirilmez, sahte analiz veya yüzde üretilmez.

Sayfa seçimi 180 ms kısa belirme efekti kullanır. Timer ve bitmap kontrollerle dispose edilir. SPI_GETCLIENTAREAANIMATION ve yüksek kontrast durumu yalnız okunur. Hareket kapalıysa halka sabit, sayfa efekti kapalıdır. Windows ayarları değiştirilmez. Bazı sistem tarih/kaydet/mesaj pencereleri Windows'un yerel görünümünü kullanır.

## Doğrulama

- Release çözüm derlemesi 0 hata ve 0 uyarı.
- dotnet test tests/GymCore.UnitTests -c Release --no-restore → 95/95.
- dotnet test tests/GymCore.IntegrationTests -c Release --no-restore → 61/61.
- WinFormsSmoke --appearance-only iki modda geçti. Gece/gündüz, altı ekran, tablo satır renkleri, detaylar, menüler, geçersiz tarih reddi ve gerçek Gemini yanıtı doğrulandı. Halka frame ilerlemesi, kilitli alanlar, sonuç sonrası tekrar etkinleştirme ve timer durması kontrol edildi.
- WinFormsSmoke --skip-ai ve --standard --skip-ai her biri 86 işlemle geçti. Yedi ekranda iki mod aynı kontrol/yerleşim/veriyi verdi. Bu koşular AI kanıtı değildir; AI ayrı appearance kayıtlarında doğrulandı.
- 880–1920 pencere genişlikleri test edildi. Yeni Windows çözünürlük/DPI matrisi testi yapılmadı.
- Boş yerel hedefe Setup kurulumu çıkış 0. 354 dosya paketle eşleşti. Standard ve Demo masaüstü kısayolları gerçek kurulu exe'yi açtı, tema geçişleri UIAutomation ile doğrulandı. Temiz Windows işletim sistemi testi değildir.
- Üç iş veritabanının kayıt özetleri değişmedi. Yazma testleri yalıtılmış sentetik şemalardadır.

[Demo kanıtı](appearance/demo.json) · [Standard kanıtı](appearance/standard.json) · [Demo regresyonu](appearance/demo-regression.json) · [Standard regresyonu](appearance/standard-regression.json)

![Kurulu Demo gece modu](../report/standard/screens/night-installed-demo.png)
![Gerçek istek sırasında](../report/standard/screens/dark-ai-loading.png)
