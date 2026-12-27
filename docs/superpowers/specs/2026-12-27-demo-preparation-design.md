# GymCore AI — kullanıcı deneyimi ve yalıtılmış demo hazırlığı

Kullanıcı 27.12.2026 tarihinde UX/iş akışı incelemesini, ayrı `gymcore_demo`, 15 sentetik üye/3 paket, ilişkili geçmiş, tekrar çalıştırmada çoğalmama ve doğrulanmış değişikliklerin yayımlanmasını istedi. Ardından DevExpress yetkisi henüz olmadığını doğrulayıp bağımsız hazırlıklara devam edilmesini seçti. Bu çalışma yalnız o bağımsız kapsamı uygular. Mimari ve mor-beyaz tasarım/logo korunur.

## Yaklaşım

Mevcut `gymcore`/`gymcore_test` korumalarını genişleterek aynı giriş yolunu kullanmak, yanlış hedef riskini artırır; seçilmedi. Üretim verisini kopyalamak da sentetik veri şartına aykırıdır. Ayrı, açık `AddGymCoreDemoInfrastructure` kaydı ve yalnız gerçek `gymcore_demo` adını kabul eden seeder/komut aracı kullanılır. Bu ayrım aynı mimari içindedir; yeni web/servis altyapısı veya yeni ürün modülü eklenmez.

## Veri ve güvenlik sözleşmesi

- `gymcore` ve `gymcore_test` üzerinde yalnız salt-okunur inceleme ve öncesi/sonrası bütünlük karşılaştırması yapılır. Ayham isim eşleşmesi bu bağlantıda bulunmadı; kayıtlar isimle birleştirilmez, taşınmaz veya silinmez. Gerçek kimlik/ödeme ayrıntıları GitHub'a yazılmaz.
- Demo yeni, UTF-8 ve ICU tr-TR PostgreSQL veritabanıdır. Mevcut sunucu/Windows dil-bölge ayarları değişmez. Var olan demo veritabanı silinmez/resetlenmez.
- Application blueprint'i 15 iletişimsiz sentetik kişi, 3 paket, aktif/süresi bitmiş/gelecek üyelikler, tam/kısmi tahsilatlar ve geçerli zamanlarda açık/kapalı ziyaretler tanımlar. Entity üretimi Domain factory'lerinden geçer. Demo geçmişi ilk kurulum fixture'ıdır; normal satış servisinin geçmiş tarih kuralı değiştirilmez.
- Seed tek transaction ve beş tablo kilidi altında yapılır. Kalıcı seed işareti yalnız demo şemasının comment metadata'sındadır; ana veri modeline tablo/migration eklenmez. Seed işaretliyse yeniden çağrı hiçbir kaydı değiştirmez; dolu fakat işaretsiz şema reddedilir. İşaret, tüm kayıtlarla aynı transaction'da yazılır.
- Testler yalnız `gymcore_demo` içinde her teste ait benzersiz şemaları kullanır. Eski PostgresFixture ve üretim validator'ı aynen kalır. Temizleme yalnız testin kendi oluşturduğu şemaya uygulanır.
- Demo tarihi ilk seed gününe bağlıdır; otomatik tarih taşıma, reset veya yeni kayıt üretme yoktur. Birkaç hafta sonraki sunumda durumlar zamanla değişebilir; reset ayrıca açık yetki ister.

## İş akışı inceleme sınırı

Üye kişi kaydı, paket tanımı ve üyelik ilişkilendirmesi ayrı servis/tablolarla korunur. Üyelerden seçili ID ile üyelik başlatma ve değişiklik sonrası tüm ekranları yenileme UI takip işidir. Statik düğme envanteri canlı tıklama testi değildir. Pasif düğme nedenleri, kapalı/açılabilir Yönetim grubu ve tek Genel Bakış hedefi UX takip listesine alınır.

## Teslim/kanıt

DevExpress içermeyen bir komut aracı demo veritabanını hazırlar ve mevcut Application servislerinden test/PDF analizi sağlar. Bu araç GUI masaüstü uygulaması veya onun yerine sunum değildir. Gerçek GUI demo kısayolu, `--demo` başlangıcı, demo banner'ı, PDF düğmesi, güncel ekran görüntüleri ve canlı bütün form kontrolleri yetkili DevExpress build'ine bağlı kalır. Bağımsız servis/PDF/AI kanıtı açıkça kendi katmanıyla etiketlenir. Yeni sahte ekran üretilmez.
