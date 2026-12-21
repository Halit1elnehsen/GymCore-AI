# Ortam doğrulaması

Son güncelleme: 13.12.2026. PostgreSQL 18.7, EF Core/Npgsql migration'ı, DevExpress ve Gemini Developer API bağlantısı doğrulandı.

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
| Gemini Developer API | `GEMINI_API_KEY` yalnız kullanıcı kapsamındaki ortam değişkeninden okundu; değeri göstermedik veya kaydetmedik. `GEMINI_MODEL` kullanıcı ortamında tanımlı değil. Bu nedenle uygulamanın etkin varsayılanı `gemini-3.5-flash-lite`. Canlı `GET /v1beta/models` yanıtında `models/gemini-3.5-flash-lite` için `generateContent` desteği doğrulandı. | Hazır; T01.2 ve T03 doğrulandı |
| Repository | `https://github.com/Halit1elnehsen/GymCore-AI`, public, varsayılan `main` | Hazır |

**T01.2 başlangıç smoke'u (12.12.2026):** Resmî Interactions API için `gemini-3.8-flash` ile sentetik istek denendi; 30 sn ve 15 sn sınırlarında yanıt gelmedi. Gerekçe kayda alınarak resmî `generateContent` REST yedeği kullanıldı: `POST /v1beta/models/gemini-3.8-flash:generateContent` — HTTP 200, `finishReason=STOP`, kısıtlı JSON şemasıyla `{"status":"ok"}` yanıtı ayrıştırıldı. Geçersiz sentetik anahtar denemesi HTTP 400 `INVALID_ARGUMENT` ve “API key not valid” ile reddedildi. İsteklerde yalnız sentetik metin kullanıldı; kişisel veri yok. Resmî kaynaklar: [Gemini API başlangıç ve Interactions](https://ai.google.dev/gemini-api/docs/get-started), [Gemini API REST referansı](https://ai.google.dev/api/generate-content), [Gemini yapılandırılmış çıktı](https://ai.google.dev/gemini-api/docs/structured-output).

Parola, gerçek API anahtarı veya bağlantı dizesi rapora ya da depoya eklenmedi.

## T04 kalite doğrulaması ve DevExpress DX1000 — 13.12.2026

T04 Release doğrulamasında DevExpress WinForms/Charts 26.1.7 paketleri restore edildi. Release derlemesi 0 hata ile başarılı oldu, fakat DX1000 uyarısı tekrarlandı. Deneme anahtarına ait hassas lisans bilgisi bu belgeye veya GitHub'a yazılmadı; uygulama DLL/EXE dosyası repoya eklenmedi.

DX1000, DevExpress dokümantasyonunda ürün kitaplıklarının deneme/değerlendirme sürümü olarak açıklanır ve uyarı metninde yeniden dağıtımın yasak olduğunu belirtir. Güncel Universal EULA bölüm 1.4, deneme kullanımını 30 günlük değerlendirmeyle sınırlar; trial lisansı altında uygulama oluşturulmasına veya yeni yazılım projesine başlanmasına izin vermez. Bu hüküm, ders föyündeki 30 günlük denemeyi kullanabilirsiniz önerisiyle uyuşmuyor. Öğretim elemanının önerisi, tedarikçi lisans koşullarını değiştirmez.

Bu nedenle DX1000 gizlenmedi ve v1.0.0 etiketi/Release oluşturulmadı. Uygun DevExpress lisans hakkı doğrulanana kadar temiz WinForms Release build, uygulama dağıtımı ve T04 temiz kurulum UI uçtan uca kontrolü BLOCKED durumundadır. Bağımsız .NET birim/entegrasyon testleri, kod incelemesi ve dokümantasyon kontrolleri tamamlandı. Bu kayıt lisans hakkında hukuki danışmanlık değildir; uygulama dağıtımını durduran teknik ve lisans koşulu kaydıdır.

Resmî kaynaklar: [DX1000 ve .NET lisans anahtarı](https://docs.devexpress.com/GeneralInformation/405494/trial-register/set-up-your-dev-express-license-key); [DevExpress Universal EULA, §1.4](https://www.devexpress.com/support/eulas/universal.xml).

## T04 temiz klon ve kalite taramaları

GitHub public repository'si ayrı çalışma yoluna klonlandı. Klon a927f298803b39511305fb761a50bc5f2234f93f commit'ine geldi. Bu klondan 54 birim ve 48 PostgreSQL entegrasyon testi geçti. Entegrasyon fixture'ı yalnız gymcore_test adını kabul eder; gerçek gymcore veritabanı T04'te kullanılmadı.

T04'teki NuGet vulnerability taraması tüm alt bağımlılıklarıyla çalıştırıldı ve bilinen açık bulmadı. Mevcut kullanıcı ortamındaki Gemini anahtarı ve PostgreSQL bağlantı/parola değerleri, tracked dosyalar ile tüm Git geçmişinde tam değer eşlemesiyle tarandı; eşleşme bulunmadı. Genel Gemini anahtarı biçimi taramasında da eşleşme yoktu. Domain veya Presentation kaynaklarında GymCoreDbContext ya da doğrudan SQL erişimi bulunmadı; Presentation'daki Npgsql kullanımı yalnızca bağlantı dizesi doğrulaması içindir.

Ek dotnet format doğrulaması başarılı olmadı: .editorconfig CRLF isterken 82 tracked C# dosyasının 76'sı LF veya karışık satır sonu kullanıyor. Bu fark 6.124 satır sonu, 16 boşluk ve iki migration karakter kodlaması bildirimi üretti. Toplu otomatik biçimlendirme yapılıp gereksiz kaynak değişikliği yaratılmadı. Derleme, birim testleri ve entegrasyon testleri başarılıdır. Yük testi yapılmadı.

**T03 model doğrulaması (13.12.2026):** İlk uygulama içi ölçümlerde `gemini-3.8-flash` HTTP 503 ve 30 saniyelik zaman aşımı verdi. Canlı model listesinde `gemini-3.5-flash-lite` için `generateContent` desteği doğrulandı. `GEMINI_MODEL` boş bırakılarak açılan yeni uygulama sürecinde bu varsayılanla gerçek toplu ölçüler gönderildi. Şemalı analiz HTTP 200 ile 1,346 saniyede tamamlandı. Aynı varsayılanla ikinci başarılı uygulama analizi de alındı. İstek 30 saniye sınırını ve tek sınırlı tekrar kuralını korur. Model yanıtları ve API anahtarı bu dosyaya kaydedilmedi.

## 21.12.2026 — Final rapor ve lisans dağıtım kapısı

Kurulu `DevExpress_License.txt` ile son derlemede DX1000 evaluation/trial uyarısı görülmüştür. Güncel [DevExpress WinForms Controls EULA](https://www.devexpress.com/support/eulas/winforms-controls.xml) §1.4 trial altında uygulama oluşturmayı ve trial dosyalarının dağıtımını yasaklar; §6 dağıtımı yalnızca izin verilen koşullara bağlar. §1.2.1, kaynak kodu veya tasarım varlıklarını bir AI aracına oluşturan/değiştiren talimat veren kişiyi de geliştirici olarak tanımlar. Yazılı ücretsiz yetki gelmeden DevExpress kullanan kaynak veya tasarım varlığı üzerinde çalışma, tam Release derlemesi, Setup.exe, temiz kurulum ve v1.0.0 yayını başlatılmadı.

T03 canlı Gemini analizi ve DevExpress arayüz görüntüleri daha eski çalışma kanıtlarıdır. 21.12.2026 tarihinde gerçek Gemini API adapter’ı sentetik ölçülerle ayrıca doğrulandı. Yeni UI ile Gemini akışı bu turda doğrulanmadı. Anahtar, parola ve connection string çıktı veya rapora yazılmadı.

## 21.12.2026 — Ücretsiz PDF ve DevExpress lisans koşulları

- Güncel [WinForms Controls EULA §1.3–1.4](https://www.devexpress.com/support/eulas/winforms-controls.xml) ücretsiz kullanım hakkını yalnız açıkça `FREE`/`COMPLIMENTARY` diye işaretlenmiş ürüne verir; Trial/Evaluation ile uygulama oluşturma ve DevExpress dosyalarını dağıtma yasaklanmıştır. Güncel [ücretsiz ürün sayfasında](https://www.devexpress.com/Products/Try/) WinForms bulunmuyor. Eski resmî [öğrenci/ücretsiz WinForms programı](https://supportcenter.devexpress.com/ticket/details/t403435/free-set-of-our-winforms-controls) sonlandırılmış. Üniversitenin bu öğrenciye atanmış geçerli koltuğu veya DevExpress’in yazılı Complimentary hakkı bulunmadıkça UI build/Setup/ekran görüntüsü blocked. Ücretli satın alma yapılmayacak.
- PDF çıktısı için QuestPDF `2026.9.2` paketinin `.NET 10` hedefi ve `Community` lisansı incelendi. Güncel lisans bireysel öğrenme/evaluation kullanımı ve koşulları uyan akademik projeler için ücretsizdir; MIT/OSI lisansı değildir. Uygulama tek bir PDF özelliği için Community kapsamını kullanır. Proje hiçbir DevExpress hakkı kazanmaz. Kaynaklar: [QuestPDF lisans ayarı/Community uygunluğu](https://www.questpdf.com/license/configuration.html), [NuGet 2026.9.2](https://www.nuget.org/packages/QuestPDF/2026.9.2).
- WiX v6 Burn, tek `.exe` bundle üretebilen ücretsiz araç adayıdır. WiX’in resmi repo notuna göre bakım ücreti gelir elde eden kullanımda gerekir; kaynak pakete henüz başlanmadı. Uygulama DevExpress yetkisi çözülmeden setup dosyası üretmek yoktur. Kaynaklar: [WiX Toolset](https://github.com/wixtoolset/wix), [Burn bundle belgeleri](https://docs.firegiant.com/wix/).
