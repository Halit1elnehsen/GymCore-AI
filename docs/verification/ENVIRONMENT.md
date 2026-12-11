# Ortam doğrulaması

Son güncelleme: 12.12.2026. PostgreSQL 18.7, EF Core/Npgsql migration'ı, DevExpress ve Gemini Developer API bağlantısı doğrulandı.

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
| Gemini Developer API | `GEMINI_API_KEY` yalnız kullanıcı kapsamındaki ortam değişkeninden okundu; değer gösterilmedi veya kaydedilmedi. `GEMINI_MODEL` henüz tanımlı değil. Resmî model listesi `GET /v1beta/models` — HTTP 200, 50 model; `models/gemini-3.8-flash` listede ve `generateContent` destekli. | Hazır; T01.2 tamamlandı |
| Repository | `https://github.com/Halit1elnehsen/GymCore-AI`, public, varsayılan `main` | Hazır |

**T01.2 smoke (12.12.2026):** Resmî Interactions API için `gemini-3.8-flash` ile sentetik istek denendi; 30 sn ve 15 sn sınırlarında yanıt gelmedi. Gerekçe kayda alınarak resmî `generateContent` REST yedeği kullanıldı: `POST /v1beta/models/gemini-3.8-flash:generateContent` — HTTP 200, `finishReason=STOP`, kısıtlı JSON şemasıyla `{"status":"ok"}` yanıtı ayrıştırıldı. Geçersiz sentetik anahtar denemesi HTTP 400 `INVALID_ARGUMENT` ve “API key not valid” ile reddedildi. İsteklerde yalnız sentetik metin kullanıldı; kişisel veri yok. Resmî kaynaklar: [Gemini API başlangıç ve Interactions](https://ai.google.dev/gemini-api/docs/get-started), [Gemini API REST referansı](https://ai.google.dev/api/generate-content), [Gemini yapılandırılmış çıktı](https://ai.google.dev/gemini-api/docs/structured-output).

Parola, gerçek API anahtarı veya bağlantı dizesi rapora ya da depoya eklenmedi.
