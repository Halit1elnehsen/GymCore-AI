# İncelenmiş yerel şema yükseltmesi

Yalnız Windows, yerel gymcore veya gymcore_demo ve public şeması kabul edilir. Kullanıcı ortamındaki bağlantı okunur. Araç, AddMembershipFreezes dışında bekleyen migrasyon varsa durur. İlk kurulum yerine geçmez.

Önce tüm uygulama örneklerini kapatın. PostgreSQL 18 pg_dump ve pg_restore kurulu olmalıdır. Kullanıcının bağlantı hesabı yedek ve DDL işlemlerine yetkili olmalıdır. pg_dump parolayı yalnız çocuk işlemin ortamından alır. Yerel yedek dizini kullanıcı ve SYSTEM izinleriyle sınırlandırılır. Geri yükleme otomatik yapılmaz.

Repo kökünde dotnet run --project tools/GymCore.Migrate -c Release -- gymcore veya gymcore_demo çalıştırılır. Mevcut beş tablonun özetleri değişirse araç hata verir. Yeni tablo için tablo kısıtları, FK ve indeks migration sınıfında tanımlıdır.
