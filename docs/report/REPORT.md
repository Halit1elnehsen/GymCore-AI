# YMH219 proje teslimi

[Standart WinForms teknik raporu](standard/GymCore-Final.pdf) ve [PowerPoint sunumu](GymCore-AI-Sunum.pptx) 29 Aralık son kontrolüne aittir. Önceki tarihli DevExpress belgeleri bu sürümün kabul kaydı değildir.

| Föy veya şablon | Kanıt | Durum |
|---|---|---|
| Bireysel katkı, konu sınırı, öğrenci bilgileri | s. 1–2 ve 26 | Yerel kapakta bilgiler var. Öğrenci kişisel katkı ve kazanımlarını doğruladı. Sınıftaki konu sayısı ve akademik kabul bağımsız doğrulanamadı. |
| C#, Visual Studio 2026 ve masaüstü | s. 4, proje dosyaları | Windows üzerinde .NET 10 CLI ile derlendi. IDE kullanım geçmişi ayrıca doğrulanmadı. |
| DevExpress | s. 4, 23 ve sunum s. 3 | **Karşılanmadı.** Standart WinForms için öğretim elemanı onayı yok. |
| Amaç, kapsam, ihtiyaçlar ve Gantt | s. 4–6 | Dört günlük plan ve sonraki doğrulama ayrıldı. |
| UML ve OOP | s. 7–12 | Class, Use Case, Activity, Sequence ve Interaction ile gerçek kod örnekleri |
| CRUD, ilişkiler ve doğrulama | s. 13–21 | Formlar, iş kuralları ve altı tablonun ER şeması |
| Yapay zekâ | s. 2 ve 20 | Gerçek Gemini yanıtı, yalnız toplu ölçümler. Geliştirmedeki yapay zekâ desteği açıklandı. |
| PDF ve kurulum | s. 22, 24–25 | [PDF örneği](standard/GymCore-Demo.pdf), [kurulum ekranları](standard/screens) ve x64 kurucu |
| Zorluklar, ilave modüller, sonuç ve kaynaklar | s. 23, 26–27 | Teknik değerlendirme ve sınırlamalar |
| GitHub ve güvenlik | [README](../../README.md) | Ayrı alternatif dal, kullanıcıya özel yapılandırma |
| Sunum ve canlı gösterim | [Sunum akışı](SUNUM.md) | Uygulama testi yapıldı. Sınıf sunumu bekliyor. |

Föy §5 yapay zekâyı bonus olarak anarken §2.5 ve rubrik zorunlu tutuyor. Bu nedenle Gemini zorunlu olarak ele alındı. Şablon §3.3 gereği PDF çıktısı da zorunlu kabul edildi. Öğretmen değerlendirmesi veya puan tahmini yapılmadı.

## Ortak arayüz doğrulaması

Standard ve Demo aynı exe, MainForm ve yedi ekranı kullanır. Mod yalnız veri bağlantısını ve Demo etiketini belirler. İki mod aynı sentetik veriyle konum, boyut, renk, yazı tipi, düğme ve tablo bakımından eşleşti. Gerçek gymcore içeriğiyle gymcore_demo içeriğinin farklı görünmesi beklenir. Eski DevExpress kısayolu yerelde arşivlendi.

[Karşılaştırma](standard/screens/mode-comparison.png) ve final raporundaki 28. sayfa aynı test verisiyle iki arayüzü gösterir. Setup.exe bu sürüm için yeniden derlendi ve kuruldu. Temiz Windows işletim sistemi testi yapılmadı.


## Üyelik dondurma ve son testler

33 sayfalık güncel raporun 7–11. sayfaları yeni UML diyagramlarını, 21. sayfası altı tablonun ER şemasını, 29–30. sayfaları dondurma ekranları ve ödeme kontrollerini içerir. 95 birim ve 61 PostgreSQL entegrasyon testi geçti. Canlı düğme denemeleri [Demo](../verification/button-checks/demo.json) ve [Standard](../verification/button-checks/standard.json) dosyalarında kayıtlıdır. Bu dosyalar yalnız sentetik şema denemelerini listeler. Üretimde iş verisi değiştirilmedi.

31. sayfa üye filtreleri, aktifleştirme ve güvenli silmenin güncel ekranlarını açıklar. Üye durumu değişikliği için yeni migrasyon gerekmedi.


32–33. sayfalar yeni ana düğmeleri, İşlemler menüsünü ve detay sekmelerini gösterir. Veri modeli ve iş kuralları aynı kaldı. Yeni migrasyon gerekmedi. Gerçek AI yanıtı dış servis yoğunluğu sonrası ayrıca doğrulandı.
