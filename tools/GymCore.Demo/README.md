# Sentetik sunum verisi hazırlığı

Bu, Windows masaüstü uygulamasından ayrı, **DevExpress içermeyen komut aracıdır**. Yalnız `gymcore_demo.public` üzerinde demo hazırlığı yapar; mevcut `GymCore.Presentation` uygulaması `gymcore_demo` desteğine henüz bağlanmadığı için hazır GUI demosu değildir.

Repo kökünden:

```powershell
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release -- prepare --save-user-setting
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release -- status
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release -- pdf <yeni-pdf-dosyası>
dotnet run --project tools/GymCore.Demo/GymCore.Demo.csproj -c Release -- ai
```

`prepare`, varsa `ConnectionStrings__GymCoreDemo` ayarını süreç/kullanıcı ortamından okur. Yoksa mevcut yerel `ConnectionStrings__GymCore` değerinin yalnız DB adını bellekte `gymcore_demo` yapar; eski ayarı değiştirmez. Sunucu yalnız localhost/127.0.0.1/::1 olabilir. Gerekli yerel DB yetkisi yoksa işlem durur; başka DB'ye yönlendirme yoktur. Parola/anahtar yazdırılmaz. `--save-user-setting` sadece yeni demo bağlantısını Windows kullanıcı ortamına kaydeder; repoya yazmaz.

- Eksik `gymcore_demo`, template0/UTF8/ICU tr-TR ile oluşturulur. Var olan DB silinmez veya dönüştürülmez. Dil/bölge ayarı değiştirilmez.
- Migration yalnız doğrulanmış demo hedefinde uygulanır. Beklenmeyen tablo veya dolu/işaretsiz şema reddedilir.
- İlk kurulum 15 sentetik kişi, 3 paket, 15 üyelik, 15 ödeme ve 13 ziyaret oluşturur. Tüm adlar Demo ile başlar; telefon/e-posta yoktur.
- Başlangıç senaryosunda 11 aktif kişi, 3 yaklaşan bitiş, tam/kısmi tahsilatlar, geçmiş/gelecek üyelikler ve bir açık ziyaret bulunur. Verinin zaman kapsamı ilk seed günüdür; tarihler tekrar çağrıda ileri taşınmaz.
- Tek transaction + tablo kilitleri + şema comment işareti sayesinde tekrar/eşzamanlı seed çoğaltmaz; operatör düzenlemeleri korunur. Otomatik reset yoktur.
- PDF komutu yalnız toplu metrikleri salt-okunur transaction içinde alır; yeni dosya yaratır, var olan PDF'nin üzerine yazmaz.
- AI komutu aynı demo toplu metriklerini gerçek Gemini API'ye gönderir. Gerçek kişi/ID/iletişim bilgisi gönderilmez; yanıt yerine sahte veri üretilmez. Yerel `GEMINI_API_KEY` gerekir.
- `status`/`pdf`/`ai` seed veya migration yapmaz. Gerçek `gymcore` ve `gymcore_test` hedefleri bu araca bağlanamaz.

## Yalıtılmış test

```powershell
dotnet test tests/GymCore.UnitTests/GymCore.UnitTests.csproj -c Release --no-restore
dotnet test tests/GymCore.IntegrationTests/GymCore.IntegrationTests.csproj -c Release --no-restore --filter FullyQualifiedName~PresentationDemoIntegrationTests
```

Demo entegrasyon testleri, ayarlanmış `gymcore_demo` içinde her denemede yeni `presentation_demo_<guid>` şeması yaratır. Yalnız o şema temizlenir. `public` demo kayıtları ve `gymcore_test` korunur. Diğer eski entegrasyon testleri hâlâ yalnız `gymcore_test` kabul eder; korumaları gevşetilmedi. Eksik demo ayarı PASS/skip sayılmaz, test başarısız olur.

Masaüstündeki **GymCore AI Demo Hazirlik** kısayolu yalnız bu komut aracının `prepare` eylemini açar; GUI uygulaması/Dashboard açtığı iddia edilmez. Gerçek GUI demo kısayolu ve görünür demo banner'ı yetkili DevExpress build'ini bekler.

Kaynak: [PostgreSQL 18 CREATE DATABASE](https://www.postgresql.org/docs/18/sql-createdatabase.html).
