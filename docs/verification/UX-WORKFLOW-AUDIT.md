# Spor salonu operatörü iş akışı — kaynak incelemesi

**Tarih:** 27.12.2026. Kullanıcı DevExpress yetkisinin henüz sağlanmadığını belirtti ve bağımsız hazırlıkların sürdürülmesini seçti. Bu belge kaynak incelemesidir; düğmeler canlı uygulamada tıklanmış, yerleşim/DPI doğrulanmış veya UI sorunları düzeltilmiş sayılmaz. Bu çalışmada Presentation dosyaları değiştirilmedi. Mor-beyaz tema ve resmî ICO korunur.

## Düğme ve olay envanteri

| Ekran / düğmeler | Kaynakta olay / akış | Operatör açısından bulgu / sonraki düzeltme |
|---|---|---|
| MainForm — sol menü | `NavigationElementClick → Navigate(route)` | `Group` öğeleri `Expanded=true, Enabled=false`; grup okları işlevli değil. Yönetim/Analiz etkin ve başlangıçta kapalı olmalı; tek Genel Bakış item'ı olmalı. `SelectedElement` araması root item'larını da kapsamalı. |
| MainForm — Pulse AI | `Navigate(Analytics) → RunAnalysisAsync` | Dashboard Asistana sor ve AI Asistan rotasıyla tekrarlanıyor; üst kısayolun kaldırılması planlanır. |
| MainForm — Yeni üye | `Navigate(Members) → OpenAddMemberAsync` | Üyeler sayfasındaki Yeni Üye ile yinelenir. Tek bağlamsal ana eylem tutulmalı; arayüzde henüz kaldırılmadı. |
| Üyeler — Yeni/Düzenle/Pasifleştir/Sil/Yenile | Sırasıyla `AddMemberAsync/EditMemberAsync/DeactivateMemberAsync/DeleteMemberAsync/LoadAsync` | Olaylar bağlı. Düzenle/sil için seçim, pasifleştirme için aktif kişi gerekir. Pasiflik nedeni görünür yardım satırında eksik. İlişkili geçmişte silmeyi servis reddeder. |
| Üye dialog — Kaydet/İptal | Kaydet MemberInput oluşturur; İptal DialogResult.Cancel | Üye formunda yalnız kişi/iletişim bilgileri var. Canlı doğrulama ve hata sonrası alanların korunması yeniden sınanmalı. |
| Paketler — Yeni/Düzenle/Pasifleştir/Sil/Yenile | `AddPlanAsync/EditPlanAsync/DeactivatePlanAsync/DeletePlanAsync/LoadAsync` | Paket yalnız ad/süre/fiyat/aktiflik içerir; kişi atamaz. Kullanılmış pakette silme servis tarafından reddedilir; seçim/pasiflik nedenleri açıklanmalı. |
| Paket dialog — Kaydet/İptal | PlanInput / DialogResult.Cancel | Kontroller bağlı; hatalı süre/fiyat ve klavye davranışı canlı doğrulanmadı. |
| Üyelikler — Satış/Yenile/İptal/Yenileme listesi | `SellAsync/RenewAsync/CancelAsync/LoadAsync` | Satış yalnız aktif üye/paket seçeneklerini getirir. Yenileme seçili MemberId kullanır. İptal düğmesi gelecek ve ödemesiz görünümüne göre açılır; ziyaret geçmişi ayrıca serviste denetlenir. Seçim yok/başlamış/ödemeli/geçmişli nedenleri görünür olmalı. |
| Üyelik dialog — Kaydet/İptal | MemberId/PlanId/StartDate girdisi / DialogResult.Cancel | Yeni kişi veya paket yaratmaz; mevcut kayıtlara bağlanır. Üyeler ekranından seçili kişiye satış kısayolu henüz yok. |
| Ödemeler — Kaydet/Yenile | `RecordAsync/LoadAsync(selectedId)` | Ödeme, bakiyesi pozitif üyelik seçiliyse açılır. Özet fiyat/ödenen/borç gösterir; bakiyesi sıfır durumda pasif düğmenin nedeni daha açık yazılmalı. Kaydet onayı mevcut. |
| Giriş-çıkış — Giriş/Çıkış/Yenile | `CheckInAsync/CheckOutAsync/LoadAsync(memberId)` | Aktiflik, üyelik ve açık ziyaret durumu özette mevcut. Servis borcu giriş engeli yapmaz. Giriş/çıkışın pasiflik nedenleri ayrı görünür metinle tamamlanmalı. |
| AI Asistan — Analiz/İptal | `LoadAnalysisAsync(true)/_request.Cancel()` | Gerçek API servisine bağlı; tarih önizlemesi ve durum metni var. Üst kısayoldan art arda istek/iptal ve klavye akışı canlı doğrulanmalı. |
| Dashboard — Salon yoğunluğu/Gelir/Çizgi/Sütun | Dört Click handler `RenderChart` çağırır | Veri/gösterim seçimi işlevlidir; gereksiz düğme diye kaldırılmamalı. Canlı yerleşim ölçülmedi. |
| Dashboard — Asistana sor / hızlı Giriş | `RunAiAnalysisAsync/CheckInAsync` | Servis bağlantıları var. Üye seçilmeden Giriş sessizce dönebilir; seçim gerekçesi ve boş liste durumu açık olmalı. |
| Dashboard — Tümünü gör / Tümü / Giriş kaydı hazır | `CardHeader(..., navigate)` | Linkler üyelik/giriş sayfasına gider. “Giriş kaydı hazır” eylem gibi anlaşılmıyor; “Giriş-çıkışa git” gibi açık metin gerekir. |
| Dashboard — Yenile satırı | `Navigate(Memberships)` | Seçili üye/satış ID'sini aktarmıyor; yalnız sayfayı açıyor. Seçili MemberId ile modal akışına bağlanmalı. |
| PDF rapor düğmesi | UI'da yok | Application/Infrastructure PDF hizmeti ve gerçek demo PDF'si mevcut; WinForms düğmesi/SaveFileDialog akışı henüz uygulanmadı. |

Kaydet/İptal dialog'larında `DialogResult` ile çalışan düğmelerin ayrı Click handler'ı bulunmaması tek başına bozuk olay anlamına gelmez. Yukarıdaki tüm statik grupların canlı fare/klavye, hata ve iptal kontrolleri bekler.

## Seçili kişi ve veri yenileme tasarımı (uygulanmadı)

Üyeler formu kişi kaydını tutar. “Üyelik oluştur” eylemi yalnız seçili aktif `MemberDto.Id`'yi aktarır; MembershipView mevcut aktif paketlerle satış formunu açar. `MembershipService.SellAsync` aktiflik ve çakışmayı transaction içinde yeniden kontrol eder. İsim karşılaştırarak eski kayıt birleştirme yoktur.

Başarılı mutation sonrası hafif bir UI callback ile mevcut cache'lenmiş görünümler kirli işaretlenmeli; görünür ekran ve Dashboard ölçümleri güvenle yenilenmelidir. Yenileme kullanıcının arama/filtre/seçimini mümkün olduğunca korumalı; düzenlenmekte olan alanları silmemelidir. Yeni event bus, veri katmanına UI bağımlılığı veya doğrudan DbContext kullanımı eklenmez. Şu an ekranlar esas olarak kendi listesini kayıttan sonra ve gezinmeyle yeniler; uygulama genelinde otomatik yenileme tamamlanmış değildir.

## Ayham incelemesi

Yapılandırılmış gerçek `gymcore` bağlantısında Latin/Arapça örnek ad eşleştirmeleriyle kayıt bulunmadı. Yanlış kişinin ilişkileri varsayılmadı. Geçmiş ödeme/üyeliklere yazılmadı; gerçek satır ayrıntıları kamuya açık rapora eklenmedi. Sentetik testte aynı isimli iki kişinin farklı ID'leriyle yalnız seçili kişiye üyelik açıldığı ve finansal geçmişin korunduğu doğrulandı. Bu test Ayham kaydının bulunduğu iddiası değildir.

## Görsel ve canlı kabul kapıları

- Tüm toolbar'lar için dar/geniş ekran sarma, satır yükseklikleri, anlamlı tablo kolon genişlikleri, boş/seçimsiz durum ve odak sırası gerçek pencerede test edilmeli.
- Menüde tek etkin sayfa vurgusu ve açıklanabilir pasif eylemler tutulmalı. ToolTip tek başına yeterli değildir; klavye kullanıcısının da göreceği yardım/durum metni gerekir.
- 1280×720 ve %125 DPI birlikte test edilmeden PASS verilmez. Yeni gerçek form görüntüsü henüz alınmadı.
- Gerçek GUI `--demo` başlangıcı, görünür “SENTETİK DEMO” işareti, hazır Dashboard ve GUI masaüstü kısayolu yetkili uygulama build'iyle yapılacak.

UI/UX Pro Max yerel `disabled action explanation` ve `sidebar active state hierarchy` aramaları etkileşim durumunu ayırt etme ve etkin sayfayı gösterme önerileri verdi. Bu genel öneriler DevExpress uygulama testi değildir; mevcut tasarım sistemini değiştirmez.
