# Ortam doğrulaması

Tarih: 11.12.2026. PostgreSQL 18.7, EF Core/Npgsql şema migration'ı ve DevExpress doğrulandı; Gemini API anahtarı eksikliği kaydedildi.

| Bileşen | Gözlem | Durum |
|---|---|---|
| Windows | Windows 11, yapı 26300. Dil ve bölge ayarları değiştirilmedi. | Hazır |
| .NET SDK | 10.0.401 | Hazır |
| Windows masaüstü geliştirme | Visual Studio 18 Enterprise ve Managed Desktop bileşeni bulundu | Hazır |
| Git | 2.56.0.windows.1 | Hazır |
| GitHub CLI | 2.101.0; giriş yapılmış kullanıcı `Halit1elnehsen` | Hazır |
| PostgreSQL | 18.7; veri yolu `C:\PostgreSQL\18\data`; port 5432; `postgresql-x64-18` Automatic/Running. `gymcore` ve `gymcore_test` UTF-8 + ICU `tr-TR`; her ikisinde EF migration uygulanmış beş iş tablosu. | Hazır; T01.4 tamamlandı |
| `psql` | `C:\Program Files\PostgreSQL\18\bin\psql.exe`; sürüm 18.7; `localhost:5432` bağlantısı kabul ediyor | Hazır |
| EF Core/Npgsql | `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4; EF Core Design 10.0.16 ve `dotnet-ef` 10.0.16. Uygulama bağlantısı ve migration `gymcore`; entegrasyon fixture/testleri `gymcore_test` üzerinde çalıştı. | Hazır |
| Türkçe metin | Geçici tabloda UTF-8 kayıt, ICU sıralama, tam arama, önek arama, `ILIKE` ve `casefold` testleri geçti; işlem geri alındı | Hazır |
| DevExpress | `DevExpress.Win` 26.1.7 NuGet.org üzerinden restore edildi. Deneme penceresi 10.01.2027'ye kadar geçerli. | Deneme sürümü çalışıyor; DX1000 değerlendirme uyarısı var |
| Gemini | `GEMINI_API_KEY` işlem, kullanıcı ve makine kapsamlarında tanımlı değil. Dış API isteği gönderilmedi. | T01.2 engelli; anahtar güvenli biçimde ayarlanıp bildirilmeli |
| Repository | `https://github.com/Halit1elnehsen/GymCore-AI`, public, varsayılan `main` | Hazır |

Parola veya bağlantı dizesi rapora ya da depoya eklenmedi.
