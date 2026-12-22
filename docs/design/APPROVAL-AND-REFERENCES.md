# Tasarım eki — Codex ve Sporsis

Tarih: 11.12.2026. Kullanıcı 10 teknik tercihi açıkça onayladı, daha sonra geliştirmeyi yalnız Codex ile yapacağını ve dört günlük plan istediğini belirtti. Bu, plan hazırlama talebi olarak ele alınmıştır; tasarım belgesindeki işletme varsayımlarının ayrıca onaylandığı iddia edilmez. Kodlamaya geçmeden önce kullanıcı bu paketi ve tasarım §1.2, §7, §13 kararlarını onaylamalıdır. Tasarım dosyası v0.9 özgün haliyle saklanmıştır; bu ek, uygulayıcı organizasyonu konusunda onun §12 bölümüne üstün gelir.

- Tek uygulayıcı: Codex, Windows çalışma ortamı. Kullanıcı Product Owner; ChatGPT burada planlayıcıdır. Başka bir ajan zorunlu değildir. Bağımsız review yoksa Codex kendi diff'ini kontrol eder ve kullanıcıya bu sınırı bildirir.
- Takvim 11–14 Aralık 2026; 11 Aralık akşam başlangıcı, ilk gün kapasitesi sınırlıdır. Ek özellikler temel kapsamı geciktiremez.
- Sporsis (https://sporsis.com/) 11 Aralık'ta incelenen halka açık ürün sayfası: üye paneli, tahsilat/taksit, geçiş kontrolü, dashboard, dondurma, personel yetkileri. İlk sürümde yalnız önceki tasarımla örtüşen üye/paket/üyelik, kısmi ödeme, manuel geçiş, dashboard; kalanlar kapsam dışı. Site gerçek veri modeli, özel kod veya API sözleşmesi açıklamaz; GymCore tasarımı özgündür.
- Brainstorming: kullanıcının yüklediği iki PDF aynı içeriktir. Tasarım/alternatifler/onay kapısı bunlara dayanır.
- Writing-plans: yerel dosya yüklenmedi. Resmi açık kaynak sürümü https://github.com/obra/superpowers/blob/main/skills/writing-plans/SKILL.md (11.12.2026 erişim) esas alındı; görev bazlı dosya ve arayüzler, test/uygulama/doğrulama/commit döngüsü ve self-review uygulandı. Codex kendi kurulu skill sürümünü okuyup farkları kullanıcıya bildirebilir; planın kapsamını değiştirmesin.
- Teknik paketler için önceki tasarım referansları geçerli; Windows kurulum, lisans, model erişimi ve kesin yama sürümleri henüz doğrulanmamıştır.


## Kullanıcı onayı ve geliştirme yetkisi — 11.12.2026

Kullanıcı GymCore AI v0.9 tasarımını, dört günlük Master Plan'ı ve §1.2/§7'deki işletme kararlarını onayladı. Onaylanan kararlar: tek şube/operatör, ilk sürümde login/rol zorunlu değil, kısmi ödeme ve borç takibi, borçlu fakat geçerli üyeye giriş, çakışmayan ve korunmuş üyelik geçmişi, başlamamış/ödemesiz/kullanılmamış üyeliği iptal etme, sentetik demo verisi ve bonusların core sonrasına bırakılması. Tasarım kaydı Approved v1.0 olarak güncellendi.

Kullanıcı ayrıca `GymCore-AI` adlı public GitHub deposunu, `main` varsayılan dalını, Conventional Commits standardını ve `v1.0.0` hedef sürümünü onayladı. Her başarılı ve doğrulanmış görev commit edilip push edilir. Günlük ana görevler T01–T04 olarak düzenlendi; eski 16 görev T01.1–T04.3 arasında, kapsam ve mimari değiştirilmeden tutulur. Gün sonunda çalışma durdurulur ve sonraki gün için kullanıcı onayı beklenir.

## Arayüz yenileme onayı — 14.12.2026

Kullanıcı GymCore AI'nin mevcut turuncu-siyah ekranının yerine, birlikte tasarlanan açık beyaz-mavi arayüzün kullanılmasını istedi. Bu onay görsel palet ve ekran yerleşimi içindir. DevExpress WinForms, Clean Architecture, PostgreSQL/EF Core, işlev kapsamı, servis sözleşmeleri ve veri koruma kuralları aynen korunur. HTML örneği yalnızca görsel referanstır; UI doğrudan PostgreSQL'e bağlanmaz ve mevcut Application servislerini kullanır.

## Mevcut görsel kaynak kararı — 22.12.2026 eşitleme kaydı

14.12 tarihli beyaz-mavi kararın ardından kullanıcı mor Ironpulse referansını istedi. Güncel yerel kaynaklar açık gri `#F5F6FA`, beyaz yüzey ve mor `#604AE1` paletini uygular. Bu ek önceki beyaz-mavi renk tablosunu güncel görsel kaynak açısından tamamlar. Clean Architecture, Windows masaüstü DevExpress WinForms, PostgreSQL/EF Core ve Gemini korunur. Görsel kaynakların yayımlanması güncel canlı UI/DPI kabulü veya DevExpress dağıtım yetkisi anlamına gelmez.
