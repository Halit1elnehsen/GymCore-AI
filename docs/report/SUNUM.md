# GymCore AI canlı gösterim senaryosu

[13 slaytlık sunum](GymCore-AI-Sunum.pptx) ve [34 sayfalık rapor](standard/GymCore-Final.pdf) güncel standart WinForms alternatifini anlatır. DevExpress şartı için öğretim elemanının istisna onayı yoktur. Bu durumu sunum başında açıkça belirtin.

## Sunumdan önce

- Masaüstündeki GymCore AI Demo kısayolunu açın. SENTETİK DEMO ibaresini kontrol edin. İşletme veritabanını sunumda kullanmayın.
- Bağlantıları ve Gemini anahtarını yalnız yerelde tanımlayın. İnternet/kota erişimini kontrol edin. Anahtarı projeksiyona yansıtmayın.
- Demo verilerini sıfırlamayın. Kullanacağınız kişinin mevcut üyeliklerini ve açık ziyaretini kontrol edin. İsim yerine kimlik ve sözleşme satırı üzerinden ilerleyin.
- PDF için yeni bir dosya adı hazırlayın. Ekrandaki tarihler ve demo işlemleri zamanla değişeceği için belirli Dashboard sayıları vaat etmeyin.

## Yaklaşık 10 dakikalık akış

1. **Amaç ve kapsam, 1 dakika.** Kişi, paket ve üyeliğin ayrımını anlatın. Geçerli üyeliği olan kişinin borcu varken girebildiğini, donmuş kişinin giremediğini açıklayın.
2. **Mimari ve OOP, 2 dakika.** ER’de üyeliğin ödeme/ziyaret/dondurma geçmişini gösterin. Member.IsActive kapsüllemesini, MainForm : Form kalıtımını ve IBusinessAnalyst sözleşmesini gerçek dosyalardan açıklayın.
3. **Dashboard ve tema, 1 dakika.** Haftalık ve aylık grafik türlerini değiştirin. Sol menüde AI Asistan’ın altındaki Gece modu/Gündüz modu düğmesini gösterin. Standard ve Demo’nun ortak uygulama olduğunu söyleyin.
4. **Satış ve ödeme, 2 dakika.** Üyeliği bulunmayan aktif bir sentetik kişi seçin. Gerekirse yalnız Demo’da yeni sentetik kişi ekleyin. Üye detaylarından Yeni üyelik açın, uygun mevcut paketi seçin. Örneğin 3.000 TL satışta 350 TL tahsilat sonrası 2.650 TL kalan borcu ve ödeme detayını gösterin. Farklı pakette kendi tutarınızı kullanın.
5. **Ziyaret ve dondurma, 1 dakika.** Geçerli üyelikle giriş yapıp ziyareti kapatın. Üyelik İşlemler menüsünden Dondur seçin. Giriş reddini, sonra Dondurmayı kaldır işlemini gösterin. Aynı gün kaldırmada uzatma sıfırdır, neden geçmişte kalır.
6. **Gemini ve PDF, 2 dakika.** Son 30 günü seçip gerçek analiz başlatın. Bekleme halkasını ve yalnız toplu ölçümlerin gönderildiğini açıklayın. PDF raporu düğmesinden yeni dosya üretin, ekrandaki dönem/toplamla karşılaştırın.
7. **Katkı ve sınırlar, 1 dakika.** Gereksinim kararları, PostgreSQL kurulumu ve manuel denemelerdeki kişisel katkınızı anlatın. Kod/test/belgelerde aldığınız Codex ve ChatGPT desteğini açıklayın. Açık akademik ve DPI/temiz Windows koşullarını gizlemeyin.

## Sorun yaşanırsa

- Ağ veya kota hatasında ekrandaki açıklamayı okuyun. Kayıtlı gerçek AI ekranını yalnız geçmiş test kanıtı olarak tanıtın. Yeni analiz yapılmış gibi sunmayın.
- Tarih çakışırsa üyelikleri inceleyin veya farklı sentetik kişi kullanın. Koruma kuralını kapatmayın.
- Ödeme düğmesi borç olmadığını bildirirse borcu olan başka demo sözleşmesini seçin. Gerçek kayıtlara borç eklemeyin.
- Kurucu mevcut klasörün üzerine yazmaz. Sunum sırasında tekrar kurulum yapmayın; resimli kurulum ve doğrulanmış paket özetini gösterin.

Canlı işlemler demo veritabanında kalıcıdır. Test kayıtlarında kullanılan geçici şemalar ile mevcut Demo aynı veri durumu olmak zorunda değildir.
