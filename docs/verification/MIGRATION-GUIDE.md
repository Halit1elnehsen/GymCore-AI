# Mevcut standart kurulumun şemasını yükseltme

Bu yönerge yalnız membership_freezes tablosu bulunmayan eski kurulum içindir. Yeni kurulum README’deki ilk şema adımlarını kullanır. Gece modu ve belge güncellemesi yeni migrasyon gerektirmez.

1. Çalışan Standard ve Demo uygulamalarını kapatın. Yerel bağlantı değişkenlerinin doğru veritabanını gösterdiğini kontrol edin. Değerleri paylaşmayın.
2. PostgreSQL 18 pg_dump/pg_restore araçları erişilebilir olmalıdır. Araç yalnız incelenmiş ek migrasyonu doğrulanmış yerel hedefte uygular. Önce yedek alır ve yedeği doğrular.
3. Kaynak klasöründe yalnız gerekli hedef için çalıştırın:

```powershell
dotnet run --project tools/GymCore.Migrate -c Release -- gymcore
dotnet run --project tools/GymCore.Migrate -c Release -- gymcore_demo
```

Yedekler kullanıcı profilindeki GymCore/Backups altında tutulur. Araç eski iş satırlarının özetlerini karşılaştırır. Hata varsa durun, elle tablo silmeyin. [SQL değişikliği](migrations/AddMembershipFreezes.sql) yalnız yeni tablo/kısıt/indeks ekler. Mevcut üyeler, satışlar, ödemeler ve ziyaretler korunur.
