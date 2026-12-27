# GymCore AI Sunum ve Canlı Demo Akışı

**Süre:** 8 dakikalık teknik sunum + 6 dakikalık canlı demo.
**Sunum dosyası:** `GymCore-AI-Sunum.pptx`.
**Güncel durum:** Önceki koyu arayüzün ekran görüntüleri sunumdan çıkarıldı. Güncel açık renkli WinForms ekran görüntüsü lisans koşullarına uygun yazılı izin ve son Release build’i olmadığı için alınmadı. Slayt 6–7 bu eksikliği açıkça belirtir; sahte veya HTML tasarımından alınmış uygulama görüntüsü kullanılmadı.

## 8 dakikalık konuşmacı planı

| Slayt | Süre | Anlatım |
|---|---:|---|
| 1. GymCore AI | 30 sn | Spor salonu operatörünün üye, üyelik, ödeme ve giriş-çıkış kayıtlarını yöneten C# masaüstü uygulaması. Proje bireysel ve tek şube/tek operatör kapsamındadır. |
| 2. Amaç ve kapsam | 60 sn | Kısmi ödeme/borç, tarih çakışmasız üyelik ve geçmiş koruması. Uygulama içi login/rol, turnike ve çoklu şube ilk sürümde yoktur. |
| 3. Mimari | 90 sn | Domain iş kurallarını korur; Application servis/portları tanımlar; Infrastructure PostgreSQL/Gemini/QuestPDF adaptörlerini sağlar; Presentation DevExpress WinForms’tur. |
| 4. PostgreSQL modeli | 60 sn | Beş ilişkili tablo. Membership satışındaki plan adı ve fiyatı snapshot’tır. Payment ve CheckIn geçmişi FK kurallarıyla korunur. |
| 5. OOP kararları | 90 sn | `Member` kapsüllemesi, `IBusinessAnalyst` üzerinden polimorfizm, `IReadOnlyList<T>`/`Dictionary<TKey,TValue>` koleksiyonları ve DomainException eşlemesi. Kaynak örnekleri final rapor Ek C’dedir. |
| 6. Demo ve güncel UI kanıt durumu | 60 sn | Sentetik T03 demo günlüğü 13.12.2026 tarihli eski bir testtir. Eski ekran görüntüleri slayttan kaldırıldı; güncel açık renkli masaüstü arayüzünün gerçek görüntüsü lisans yetkisi gelene kadar eksik. |
| 7. Test, Gemini, PDF ve teslim kapısı | 90 sn | 61/61 unit, 49/49 PostgreSQL integration testleri; Gemini adapter’ın sentetik ölçülerle gerçek API denemesi; 22.12’de gerçek DB aggregate PDF örneği. UI PDF düğmesi, güncel screenshots, final app build ve Setup lisans izni bekliyor. |

## 6 dakikalık canlı demo — yalnız yetki ve build sağlandığında

### Önkoşullar

1. DevExpress’ten veya üniversiteden bu proje için geçerli, ücretsiz yazılı geliştirme/dağıtım izni alınmış olmalı.
2. Güncel DevExpress Release build’i derlenip test edilmiş olmalı.
3. Ayrı, boş bir demo PostgreSQL ortamı ve yalnız sentetik seed verisi hazırlanmalı. Mevcut `gymcore` DB’sine CRUD, seed veya temizleme yapılmamalı.
4. Gemini anahtarı yerel kullanıcı ortamında olmalı; terminal/ekran paylaşımında değer gösterilmemeli.
5. Ekran çözünürlüğü/DPI ayarı kaydedilmiş olmalı. Bu senaryo 1280×720/%125 DPI testi yapılmış olduğunu varsaymaz.

### Gösterim sırası

1. **Dashboard (30 sn):** Yalnız yetkili GUI build'i demo moduna bağlandıktan sonra `gymcore_demo` bağlantısını ve hazır sentetik başlangıç göstergelerini aç. Üretim/test DB'sine yönlendirme yapma.
2. **Üye/paket (45 sn):** Hazır `Demo Üye 01/02` kayıtlarını ve paket süresi/fiyatını göster; anlatım için yeni veri girişi zorunlu değildir.
3. **Üyelik (45 sn):** Üyeliği sat; başlangıç/bitiş ve satış fiyatı snapshot’ını göster.
4. **Ödeme/borç (45 sn):** Tam tutardan küçük bir kısmi ödeme kaydet; kalan bakiyeyi doğrula.
5. **Giriş/çıkış (45 sn):** Geçerli üyeliği olan, borcu bulunan demo üyeyi içeri al; sonra çıkışı kaydet.
6. **Dashboard (30 sn):** Ziyaret/tahsilat göstergelerini yenile.
7. **Gemini (60 sn):** Gönderilecek toplu metrik önizlemesini oku; kişisel alan olmadığını göster; gerçek API analizini başlat ve sonucu/limitations metnini anlat.
8. **PDF (45 sn):** Yalnız UI eylemi izinli Release build’e bağlandıktan sonra raporu kaydet; dönem ve toplam KPI’ları kontrol et. Üye/iletişim/ödeme satırı bulunmadığını göster.
9. **Kapanış (15 sn):** İşlem sonrası verileri kapat ve ayrı demo ortamını öğretmenle kararlaştırılan yöntemle bırak/temizle. Gerçek DB’ye dokunma.

### İzin/build hazır değilse

Canlı WinForms demosu yapılmış gibi davranma. `GymCore_Toplu_Isletme_Raporu_2026-12-22.pdf` gerçek PostgreSQL toplu verisi örneğini, Release test sonuçlarını ve lisans kapısını göster. Eski UI görselleri final sunumda kullanılmıyor. Bu yedek akış canlı uygulama demosu kabul kriterini tamamlamaz.

## Sunum sonunda verilebilecek kısa yanıtlar

- **Neden PostgreSQL?** Access dışı, ilişkisel FK/constraint ve transaction destekli bir DB; Npgsql/EF Core ile kullanılıyor.
- **Neden katmanlı mimari?** Formlar iş kuralı veya SQL taşımaz; Application test edilebilir use-case ve portları tutar.
- **Gemini’ye ne gönderiliyor?** Onaylı toplu sayılar ve dönem; üye adı, telefon, e-posta veya ödeme satırı değil.
- **Neden Setup.exe yok?** Güncel DevExpress trial koşulu uygulama oluşturma ve trial dosyası dağıtımını yasaklıyor. Ücretli satın alma yok; kullanıcı ücretsiz yazılı yetkiyi talep ediyor. Yazılı onaydan sonra paket ve test tamamlanacak.

Öğrenci teknik kararları kendi sözleriyle açıklamalı ve Codex/ChatGPT yardımı raporda beyan edilmelidir.

## Hazır veri takibi — 27.12.2026

`gymcore_demo` artık 15 sentetik kişi ve üç paketle hazırlanmıştır. `Demo Üye 02` kısmi ödemeli aktif üyeliği, `Demo Üye 09` geçmiş üyelik ve çakışmayan yeni üyeliği, `Demo Üye 10` süresi bitmiş geçmişi, `Demo Üye 12` gelecekteki ödemesiz üyeliği anlatmak için kullanılabilir. Satış/ödeme/ziyaret bağlantıları isimle değil kaydın ID'siyle kuruludur. Öğretmene gösterilecek ekran ve düğme akışı henüz canlı test edilmedi.

Bağımsız hazırlık aracıyla hazır veriler, gerçek [demo metrik PDF'si](examples/GymCore_Demo_Toplu_Rapor_2026-12-27.pdf), 74 birim/5 yeni demo DB testi ve gerçek Gemini adaptör yanıtı doğrulandı. Masaüstü **Demo Hazirlik** kısayolu komut aracıdır; gerçek GUI uygulaması veya Dashboard açmaz. DevExpress yetkisi hâlâ yok; güncel GUI ekranları, demo banner'ı, seçili kişiden satış/PDF UI akışı, DPI ve gerçek demo provası bekler. Bu nedenle yukarıdaki süreler hâlâ hedef sürelerdir; ölçülmüş canlı prova değildir.
