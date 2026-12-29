"""Generate public and private academic reports without changing application data.

Run at repository root with reportlab, pymupdf and pillow installed.
Optional --student-name/--student-number produce a private copy outside the repo.
"""
from pathlib import Path
from io import BytesIO
from html import escape
import argparse
import json
import re
import textwrap
import pymupdf
from PIL import Image
from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph
from reportlab.lib.styles import ParagraphStyle

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'docs/report/standard'
BUILD = ROOT / 'tmp/final-documents'
SCREENS = OUT / 'screens'
PURPLE, INK, MUTED = '#5C48DB', '#20213D', '#535A74'
SOURCE = '7e19f1315165008119636ca6bae6cf0cfd45f9c8'
BRANCH = 'https://github.com/Halit1elnehsen/GymCore-AI/tree/alternative/standard-winforms'
SETUP = 'https://github.com/Halit1elnehsen/GymCore-AI/releases/tag/winforms-appearance-preview-20261229'
for name, file in [('R', 'arial'), ('B', 'arialbd'), ('I', 'ariali'), ('M', 'consola'), ('T', 'times'), ('TB', 'timesbd')]:
    pdfmetrics.registerFont(TTFont(name, 'C:/Windows/Fonts/' + file + '.ttf'))


class Report:
    def __init__(self, personal=None, previous_toc=None):
        self.buf = BytesIO()
        self.c = Canvas(self.buf, pagesize=(595.28, 841.89))
        self.c.setTitle('GymCore AI - Final Proje Raporu')
        self.c.setAuthor('GymCore AI proje sahibi')
        self.personal, self.previous_toc = personal, previous_toc or []
        self.number = 0
        self.toc = []
        self.figures = []

    def line(self, value, x, y, size=11, font='R', color=INK, right=False):
        assert 0 <= y < 798, (self.number, value, y)
        self.c.setFillColor(color)
        self.c.setFont(font, size)
        width = pdfmetrics.stringWidth(value, font, size)
        assert (x-width if right else x) >= 35 and (x if right else x+width) <= 560, value
        (self.c.drawRightString if right else self.c.drawString)(x, 841.89-y, value)

    def paragraph(self, value, y, size=11, width=495, x=50, color=INK):
        style = ParagraphStyle('body', fontName='R', fontSize=size, leading=size*1.48, textColor=color,
                               spaceAfter=0, splitLongWords=True)
        para = Paragraph(escape(value).replace('\n', '<br/>'), style)
        _, height = para.wrap(width, 700)
        assert y+height < 786, (self.number, value[:50], y, height)
        para.drawOn(self.c, x, 841.89-y-height)
        return y+height+14

    def block(self, title, body, y, size=11):
        self.line(title, 50, y, 12.5, 'B', PURPLE)
        return self.paragraph(body, y+13, size=size)+12

    def page(self, title, key=None, toc=False):
        self.number += 1
        self.c.bookmarkPage(key or 'p'+str(self.number))
        if toc:
            self.toc.append((title, self.number, key or 'p'+str(self.number)))
            self.c.addOutlineEntry(title, key or 'p'+str(self.number), 0)
        if self.number > 1:
            self.line('GYMCORE AI / YMH219', 50, 31, 8.5, 'B', PURPLE)
            self.line('STANDARD WINFORMS / ARALIK 2026', 545, 31, 8.5, 'R', MUTED, True)
            self.line(title, 50, 80, 18, 'B')
        self.c.setStrokeColor('#DFDEEB')
        self.c.line(50, 44, 545, 44)
        self.c.setFillColor(MUTED); self.c.setFont('R', 8)
        self.c.drawString(50, 29, 'Fırat Üniversitesi / Yazılım Mühendisliği / Final raporu')
        self.c.drawRightString(545, 29, str(self.number))

    def end(self):
        self.c.showPage()

    def section(self, title, blocks, key=None):
        self.page(title, key, toc=True)
        y=127
        for heading, body in blocks:
            y=self.block(heading, body, y)
        self.end()

    def image(self, name, y, height, width=495, x=50):
        path = SCREENS/(name+'.png')
        image = Image.open(path)
        ratio = min(width/image.width, height/image.height)
        w,h=image.width*ratio,image.height*ratio
        self.c.drawImage(str(path), x+(width-w)/2, 841.89-y-h, w,h, mask='auto')
        self.figures.append((self.number, name, str(path.relative_to(ROOT))))
        return y+h

    def forms(self, title, items, key=None):
        self.page(title, key, toc=True)
        for i,(name,heading,body) in enumerate(items):
            y=109+i*337
            bottom=self.image(name,y,250)
            self.line(heading,50,y+267,11.5,'B',PURPLE)
            self.paragraph(body,y+280,10)
        self.end()

    def code(self, relative, snippet, y):
        source=(ROOT/relative).read_text(encoding='utf-8-sig')
        assert re.sub(r'\s+', '',snippet) in re.sub(r'\s+', '',source), relative
        for line in snippet.splitlines():
            lines=textwrap.wrap(line, width=86, subsequent_indent='    ', replace_whitespace=False, drop_whitespace=False) or ['']
            for part in lines:
                self.line(part,57,y,9,'M');y+=14
        self.paragraph('Kaynak: '+relative.replace('src/', ''), y+7,9,color=MUTED)
        return y+46

    def diagram(self,title,file,index=0,notes='',key=None):
        self.page(title,key,toc=True)
        # Keep vector artwork, omit the standalone diagram's own heading/footer.
        self.diagram_placeholders.append((self.number-1, str(file), index, notes))
        if notes:self.paragraph(notes,731,9.5)
        self.end()

    def draw(self):
        self.diagram_placeholders=[]
        self.page('Kapak','cover')
        logo=ROOT/'docs/report/assets/university-logo.png'
        self.c.drawImage(str(logo),231,665,133,111,mask='auto',preserveAspectRatio=True,anchor='c')
        def center(value,y,size=13,font='T'):
            self.c.setFont(font,size);self.c.setFillColor(INK)
            self.c.drawCentredString(297.64,841.89-y,value)
        center('FIRAT ÜNİVERSİTESİ',247,15,'TB')
        center('TEKNOLOJİ FAKÜLTESİ',280,13)
        center('Yazılım Mühendisliği Bölümü',300,13)
        center('YMH219 - NESNE TABANLI PROGRAMLAMA',365,14,'TB')
        center('Dersi Proje Uygulaması ve Dokümantasyonu',387,12)
        center('GymCore AI',466,24,'TB')
        center('Spor Salonu Üyelik ve Tahsilat Yönetimi',494,13)
        center('Geliştiren',560,13,'TB')
        if self.personal:center(self.personal[1]+' '+self.personal[0],583,13)
        else:center('GitHub proje sahibi: Halit1elnehsen',583,12)
        center('Proje Yürütücüleri',649,13,'TB')
        center('Dr. Öğr. Üyesi V. Cem BAYDOĞAN',670,12)
        center('Arş. Gör. Beyzanur DURMUŞ',691,12)
        center('ARALIK 2026',739,13,'TB')
        self.end()
        self.section('Önsöz ve teşekkür',[
            ('Çalışmanın çıkış noktası','Bu projede bir spor salonunda kişi kaydı, paket satışı ve tahsilatın birbirinden ayrılması gerektiğini ele aldım. Üyeliğin geçerliliği ile borcun aynı anlama gelmediğini iş kurallarına yansıttım.'),
            ('Teşekkür','Dersin proje föyünü ve rapor örneğini sağlayan öğretim elemanlarına teşekkür ederim. Raporun bölüm sırasını bu örneğe göre düzenledim.'),
            ('Yapay zekâ desteği','Kaynak kodun geliştirilmesinde, hata çözümünde, otomatik testlerde, arayüz tasarımında ve teknik belgelerin hazırlanmasında OpenAI Codex ve ChatGPT desteğinden yararlandım. Uygulamadaki Gemini özelliği ise işletmenin toplu ölçümlerini yorumlar. Geliştirmede alınan destek ile uygulamanın AI işlevini bu raporda ayrı açıkladım.'),
            ('Katkım ve sorumluluğum','Gereksinimlerin ve iş kurallarının belirlenmesine katıldım. PostgreSQL kurulumunu yaptım ve uygulamayı manuel olarak denedim. Tespit ettiğim sorunların düzeltilmesini yönlendirdim. Bu katkılar, raporun sonuç bölümünde daha ayrıntılı yer alır.'),
            ('Raporun kapsamı','Bu belge standart WinForms alternatifini anlatır. Uygulama kaynağı 29 Aralık 2026 tarihli '+SOURCE[:7]+' commitidir. DevExpress sürümü korunur. Standart arayüzün ders koşuluna eşdeğer sayılması için öğretim elemanının onayı gerekir.')], 'preface')
        self.page('İçindekiler','contents')
        y=120
        step=min(21,650/max(1,len(self.previous_toc)-1))
        for label,number,key in self.previous_toc:
            if label.startswith('Önsöz'):continue
            self.line(label,50,y,10)
            self.line(str(number),545,y,10,'B',PURPLE,True)
            self.c.linkRect('',key,(48,841.89-y-5,547,841.89-y+12),relative=0,thickness=0)
            y+=step
        assert y<786,(len(self.previous_toc),y)
        self.end()
        self.section('1. Giriş',[
            ('1.1 Projenin tanıtılması','GymCore AI, tek şubeli bir spor salonunun günlük kayıtlarını yöneten C# Windows masaüstü uygulamasıdır. Üye kişi kaydını, paket satış koşullarını, üyelik ise belirli bir kişiyle yapılan tarihli sözleşmeyi temsil eder.'),
            ('1.2 Projenin amacı','Operatör üyeliğin bitiş tarihini, kalan borcu ve giriş hakkını birlikte takip eder. Uygulama paket fiyatı değiştiğinde önceki satışın tutarını korur. Dashboard, veritabanından güncel istatistikler üretir.'),
            ('1.3 Projenin kapsamı','Üye ve paket yönetimi, üyelik satışı ve yenileme, koşullu iptal, tam/kısmi ödeme, dondurma ve giriş/çıkış temel işlevlerdir. Gemini dönem analizi yapar. PDF düğmesi son 30 günlük işletme özetini üretir. Çoklu şube, turnike ve kullanıcı rolleri kapsam dışıdır.'),
            ('Standard ve Demo','İki kısayol aynı exe ve ortak arayüzü kullanır. Standard gymcore veritabanına, Demo gymcore_demo veritabanına bağlanır. Demo sentetik veriler içerir ve ekranda açıkça işaretlenir. Testler gymcore_test veya korumalı geçici demo şemalarında çalışır.')], 'intro')
        self.section('1.4 Kullanılan teknolojiler',[
            ('Windows ve geliştirme ortamı','C#, .NET 10 ve standart Windows Forms kullanılır. Visual Studio 2026 bu bilgisayarda bulunur. Doğrulanmış Release derlemeleri .NET CLI ile yapılmıştır. Visual Studio içindeki geliştirme sürecinin tamamı ayrıca doğrulanmış değildir.'),
            ('Veri ve raporlama','PostgreSQL 18, UTF-8 ve Türkçe ICU yerel ayarıyla kullanılır. EF Core 10.0.16 ve Npgsql sağlayıcısı 10.0.4 veri erişimini sağlar. QuestPDF 2026.9.2 uygulamanın işletme PDF çıktısını üretir.'),
            ('Yapay zekâ','GeminiBusinessAnalyst, HttpClient üzerinden Gemini API çağırır. Varsayılan model kaynak kodunda gemini-3.5-flash-lite olarak tanımlıdır. GEMINI_MODEL yerel ayarıyla değiştirilebilir. Anahtar ve bağlantı parolaları kaynak kodda bulunmaz.'),
            ('DevExpress ve alternatif sürüm','Föyün 2.2 maddesi DevExpress bileşenlerini zorunlu tutar ve standart WinForms kontrollerini tek başına yeterli saymaz. Bu teslim alternative/standard-winforms dalını esas alır. main ve review/demo-dashboard dallarında DevExpress sürümü korunur. Alternatif için akademik istisna onayı henüz yoktur.'),
            ('Sürüm kontrolü','GitHub deposu herkese açıktır. Kaynak kod, anlamlı commit geçmişi, rapor ve sunum ayrı dosyalar olarak izlenir. Kurulum paketi teknik ön sürüm olarak yayımlanır.')], 'technology')
        self.diagram('2. Proje planı ve Gantt',ROOT/'docs/design/GANTT.pdf',notes='T01-T04 başlangıçta onaylanan dört günlük plandır. 27-29 Aralık ek çalışmaları ayrı gösterilir. T04 akademik kabul kapısı DevExpress istisnası nedeniyle açık kalır.',key='plan')
        self.section('2.1-2.4 Kullanıcılar ve sistem ihtiyaçları',[
            ('2.1 Sistemin kullanıcıları','Tek operatör Windows oturumu üzerinden çalışır. Üyenin uygulama hesabı yoktur. Operatör kişi kayıtlarını ve sözleşmeleri ayrı ekranlardan yönetir.'),
            ('2.3 İşlevsel ihtiyaçlar','CRUD, aktif/pasif filtreleri, geçmişsiz kaydı onayla silme, üyelik satışı, yenileme, iptal, kısmi/tam tahsilat ve ziyaret kaydı bulunur. Geçmişi olan kişiler kalıcı silinmez. Paket değişiklikleri eski satışların ad ve tutarını değiştirmez.'),
            ('Üyelik tarihleri ve dondurma','Başlangıç dahil, bitiş hariçtir. Çakışan dönemler reddedilir. Dondurma giriş hakkını durdurur ve bitişi uzatır. Erken kaldırmada yalnız gerçekten geçen günler kadar uzatma kalır. Üyeliği geçerli olan borçlu kişi giriş yapabilir.'),
            ('2.4 İşlevsel olmayan ihtiyaçlar','Türkçe arayüz ve İstanbul gün sınırı, ilişkisel bütünlük, kısa ömürlü bağımlılık kapsamı, açıklayıcı hata mesajları ve dar pencerelerde dikey kaydırma temel niteliklerdir. Koyu/açık tema ortaktır. AI isteği sırasında bekleme göstergesi görünür.'),
            ('Güvenlik ve veri ayrımı','Gizli değerler kullanıcı ortamından okunur. Gemini yalnız toplu ölçümler alır. Normal ve Demo arasında otomatik geri dönüş yoktur. Yazma testleri gerçek işletme verilerine uygulanmaz.')], 'requirements')
        uml=ROOT/'docs/design/UML-Freezing.pdf'
        for i,title in enumerate(['2.5 Class / Sınıf diyagramı','2.5 Use Case / Kullanım durumları','2.5 Activity / Dondurma akışı','2.5 Sequence / İşlem sırası','2.5 Interaction / Nesne işbirliği']):
            self.diagram(title,uml,i,notes=[
                'Seçilmiş Domain sınıfları gösterilir. Çizgiler kalıtımı değil, kimliklerle kurulan ilişkileri temsil eder. Bir üyelik birçok ödeme, ziyaret ve dondurma kaydıyla ilişkilidir.',
                'Operatör sistemin ana aktörüdür. Kişi ve paket yönetimi, üyelik işlemleri, tahsilat, ziyaret ve raporlama ayrı kullanım durumlarıdır.',
                'Kontroller başarısızsa işlem geri alınır. Geçerli işlemde dondurma geçmişi ve yeni bitiş tarihi birlikte kaydedilir.',
                'Akış yüksek düzeydeki çağrı sırasını gösterir. Üye kilidi işlemleri sıralar. Başarılı dönüşten sonra form verileri tekrar sorgular.',
                'Numaralar aynı dondurma senaryosundaki mesaj sırasını belirtir. Domain doğrudan SQL veya HTTP çağırmaz. Kalıcılık Infrastructure üzerinden sağlanır.'
            ][i],key='uml'+str(i))
        self.page('3. Proje gerçekleştirilmesi','oop1',toc=True)
        y=self.block('Katmanlı yapı','Presentation kullanıcı olaylarını Application servislerine iletir. Domain iş kurallarını korur. Infrastructure EF Core, PostgreSQL, Gemini ve PDF uyarlayıcılarını uygular. Bağımlılıklar iç katmanlara yönelir. Program.cs composition root olarak somut servisleri bağlar.',126)
        y=self.block('Kapsülleme','Member.IsActive dışarıdan doğrudan değiştirilemez. Aktifleştirme ve pasifleştirme sınıfın metotlarıyla yapılır. Kişinin kimliği ve geçmişi korunur.',y)
        y=self.code('src/GymCore.Domain/Members/Member.cs','public bool IsActive { get; private set; }',y)
        y=self.code('src/GymCore.Domain/Members/Member.cs','public void Deactivate() => IsActive = false;',y)
        y=self.block('Nesnenin kendi kuralını koruması','IsValidOn, iptal ve tarih sınırlarının yanında dondurmayı da denetler. Böylece tarih geçerli olsa bile donmuş sözleşme giriş hakkı vermez.',y)
        self.code('src/GymCore.Domain/Memberships/Membership.cs','public bool IsValidOn(DateOnly date) => CancelledAt is null && StartDate <= date && date < EndDateExclusive && !IsFrozenOn(date);',y)
        self.end()
        self.page('3. OOP sözleşmeleri ve hata yönetimi','oop2',toc=True)
        y=self.block('Arayüz ve çok biçimlilik','BusinessAnalysisService, IBusinessAnalyst arayüzüne bağımlıdır. GeminiBusinessAnalyst bu sözleşmeyi uygular. Çağıran servis HTTP yanıtının ayrıntılarını bilmez.',126)
        y=self.code('src/GymCore.Application/Abstractions/IBusinessAnalyst.cs','public interface IBusinessAnalyst\n{\n    Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct);\n}',y)
        y=self.code('src/GymCore.Infrastructure/Analytics/GeminiBusinessAnalyst.cs','public sealed class GeminiBusinessAnalyst : IBusinessAnalyst',y)
        y=self.block('Kalıtım ve generic koleksiyonlar','MainForm, Form sınıfından kalıtım alır. Application DTO’ları IReadOnlyList<T> ile tip güvenli koleksiyonlar taşır. Membership, dondurma geçmişini IReadOnlyCollection<MembershipFreeze> olarak dışarı açar.',y)
        y=self.code('src/GymCore.Presentation/MainForm.cs','public sealed partial class MainForm : Form',y)
        y=self.block('İstisna ve kaynak yönetimi','DomainException iş kuralı ihlalini temsil eder. MainForm.Run hataları yakalar ve UiErrorPresenter Türkçe açıklama gösterir. Her işlem kendi DI kapsamını kullanır. AI göstergesi finally içinde kapanır, timer ve bitmap kaynakları Dispose ile serbest bırakılır.',y)
        self.end()
        self.forms('3.1 Genel Bakış ve gece modu',[
            ('light-dashboard','Genel Bakış / gündüz','Dört kart, haftalık giriş, altı aylık tahsilat, üyelik dağılımı, yoğun saatler ve iki tablo PostgreSQL sorgularından beslenir. Bu görüntü yalıtılmış sentetik senaryoya aittir.'),
            ('night-installed-demo','Kurulu Demo / gece','Sol menüdeki Gündüz modu düğmesi temayı geri değiştirir. Bu görüntü kurulu uygulamanın mevcut demo verisini gösterir. Kart kişiler, halka sözleşmeler saydığı için sayılar aynı olmak zorunda değildir.')], 'dashboard')
        self.forms('Üyeler ve kişi detayları',[
            ('members','Üyeler ekranı','Yeni üye, Üye detayları, Düzenle ve İşlemler ana eylemlerdir. Tümü/Aktif/Pasif filtresi metin aramasıyla birlikte çalışır. Durum ve silme İşlemler menüsündedir.'),
            ('member-details-1','Üye detayları','Kişinin üyelikleri, ödemeleri ve dondurmaları ayrı sekmelerdedir. Yeni üyelik seçili kişiyi satış formuna taşır. Pasif kişide satış kapalıdır ve nedeni açıklanır.')], 'members')
        self.forms('Üye kayıt ve düzenleme formları',[
            ('member-new','Yeni üye','Ad soyad zorunludur. Telefon ve e-posta isteğe bağlıdır. Bu form kişi kaydı oluşturur. Paket veya üyelik satışı yapmaz.'),
            ('member-edit','Üye düzenle','Kişinin kimliği korunarak iletişim bilgileri güncellenir. Kaydet doğrulamayı çalıştırır, Vazgeç kayıt yapmadan kapatır. Geçmişi olan kişiler silinemez.')], 'memberforms')
        self.forms('Paket listesi ve yeni paket',[
            ('plans','Paketler','Paket adı, gün cinsinden süre, fiyat ve aktiflik ayrı tutulur. Ana eylemler Yeni paket, Düzenle ve İşlemler’dir. Pasife alma ve geçmişsiz silme menüdedir.'),
            ('plan-new','Yeni paket','Örnekte 30 günlük 750 TL paket girildi. Süre ve fiyat aralıkları Domain tarafından denetlenir. Adın benzersizliği veritabanıyla da korunur.')], 'plans')
        self.forms('Paket düzenleme ve üyelik listesi',[
            ('plan-edit','Paket düzenle','Örnek paketin fiyatı 800 TL’ye değiştirildi. Geçmiş satışlar üyelik üzerindeki ad ve fiyat kopyalarını kullanır. Sonraki paket değişikliği eski tahsilatı değiştirmez.'),
            ('subscriptions','Üyelikler','Kişi, paket, dönem, tutar ve borç birlikte görünür. Yeni üyelik, Üyeliği yenile, Ödeme al ve İşlemler ana düğmelerdir. Liste işlem sonrası otomatik güncellenir.')], 'memberships')
        self.forms('Üyelik satışı ve yenileme',[
            ('sale','Yeni üyelik','Aktif kişi mevcut aktif paketle ilişkilendirilir. Örnekte 90 günlük 3.000 TL sözleşme oluşturuldu. Çakışan tarihler reddedilir.'),
            ('renewal','Üyeliği yenile','Sistem son geçerli sözleşmeden sonraki uygun başlangıcı önerir. Yenileme yeni sözleşme satırıdır. İptal yalnız henüz başlamamış, ödemesiz ve kullanılmamış sözleşmede sunulur.')], 'sales')
        self.forms('Dondurma ve dondurma geçmişi',[
            ('freeze','Dondur formu','İşlemler menüsünden açılır. Başlangıç dahil, bitiş hariç tarih aralığı ve neden kaydedilir. Açık ziyaret veya başka üyelikle çakışma varsa işlem reddedilir.'),
            ('freeze-history','Dondurma geçmişi','Geçmiş artık üyelik detaylarının sekmesidir. Dondurmayı kaldır işlemi yalnız bekleyen dondurmada sunulur. Aynı gün kaldırmada uzatma sıfır olur, neden geçmişte kalır.')], 'freezing')
        self.forms('Ödeme ekranı ve tahsilat formu',[
            ('payments','Ödemeler','Ana eylemler Ödeme al ve Ödeme detaylarıdır. Operatör sözleşmeyi seçer. Borcu olmayan veya iptal edilmiş üyelikte açıklama görünür.'),
            ('payment','Ödeme al','Örnekte 3.000 TL borca 350 TL nakit ödendi, 2.650 TL kaldı. Ardından kalan tutar kartla tahsil edildi. Tutar pozitif olmalı ve güncel borcu aşmamalıdır.')], 'payments')
        self.forms('Ödeme detayları ve salon ziyareti',[
            ('payment-history','Ödeme detayları','Ödeme ve dondurma geçmişi aynı sözleşmenin detay sekmelerinde gösterilir. Her ödeme ayrı bir kayıt olarak saklanır.'),
            ('visits','Giriş / Çıkış','Giriş için listeden kişi, çıkış için tablodan açık ziyaret seçilir. Donmuş veya süresi dolmuş üyelik reddedilir. Geçerli üyeliğin borcu giriş hakkını tek başına engellemez.')], 'attendance')
        self.forms('Gemini analizi ve bekleme durumu',[
            ('dark-ai-loading','Gerçek API isteği sırasında','Halka döner, geçen süre ve açıklama görünür. Tarih alanları ve analiz düğmesi isteğin sonuna kadar kilitlenir. Önceki sonuç korunur. Yapay bekleme süresi eklenmez.'),
            ('dark-ai-result','Gerçek Gemini yanıtı','Sonuç yalnız toplu ölçümlerden üretilir. Öneriler operatörün değerlendirmesine sunulur. Hata veya tamamlanma halinde gösterge kapanır. Windows hareket tercihi kapalıysa halka sabittir.')], 'ai')
        self.diagram('3.2 Veritabanı ve ER diyagramı',ROOT/'docs/design/ER-DIAGRAM.pdf',notes='Altı ilişkili tablo EF Core yapılandırmalarıyla karşılaştırıldı. Bakiye ve durum hesaplanır. ExtensionDays kalıcı kolon değildir. Üye kilidi çakışan satış, fazla ödeme ve ikinci açık ziyareti engelleyen işlem akışını destekler.',key='er')
        self.page('3.3 Uygulamanın PDF çıktısı','pdf',toc=True)
        self.block('Son 30 günlük işletme raporu','PDF raporu düğmesi kayıt konumunu sorar. QuestPDF gerçek veritabanı sorgusunun toplu sonuçlarını işler. Alttaki belge yalıtılmış uçtan uca testte uygulamanın ürettiği gerçek PDF’dir. Akademik final raporu bu çıktıdan ayrı bir teslim belgesidir.',127)
        self.pdf_placeholder=self.number-1
        self.paragraph('Örnek dosya: docs/report/standard/GymCore-Demo.pdf. Aynı senaryoda satış ve tahsilat sonrasında 12 aktif kişi ve 21.900 TL dönem tahsilatı oluştu. Kurulu Demo’nun güncel sayıları farklı olabilir.',722,9.5)
        self.end()
        self.section('4. Eksiklikler, zorluklar ve çözümler',[
            ('4.1 Açık kalan teslim koşulları','Standart WinForms alternatifi, DevExpress şartını karşılıyor olarak sunulamaz. Öğretim elemanının istisna onayı beklenir. Sınıftaki konu kotası ve nihai akademik kabul doğrulanmadı. Sınıf sunumu henüz yapılmadı.'),
            ('DPI ve kurulum sınırı','880-1920 piksel pencere genişliklerinde taşma kontrolü yapıldı. 1280×720 Windows çözünürlüğü ile %125 DPI birleşimi bağımsız doğrulanmış değildir. Setup boş yerel hedefte sınandı. Yeni Windows sanal makinesinde temiz kurulum testi yapılmadı.'),
            ('Karşılaşılan sorunlar','Dar pencerede kaydırma çubuğu kullanılabilir alanı azaltıyordu. Yerleşim, kullanılabilir genişlik yeniden ölçülerek düzeltildi. Gece modu denemesinde açık kalan tablo satırları hücre stilleriyle düzeltildi. Gemini yoğunluk hatası için açıklayıcı hata eşlemesi ve bekleme görünümü eklendi.'),
            ('Veri geçmişinin korunması','Paket adının ve tutarın satış anında saklanması eski sözleşmeleri korur. Silme öncesi geçmiş kontrolü transaction içinde tekrar yapılır. Üye satır kilidi eşzamanlı işlemleri sıralar.'),
            ('4.2 Sonraki geliştirmeler','Çoklu operatör gerektiğinde kimlik doğrulama ve denetim günlüğü değerlendirilebilir. İmzalı kurulum ve geniş Windows/DPI matrisi ayrıca planlanmalıdır. Bu rapor kapsamında yeni özellik eklenmedi.')], 'limitations')
        self.section('5. Proje teslimi / ortam hazırlığı',[
            ('1. Dosyaları edinme','GitHub’daki alternative/standard-winforms dalını seçin. Kaynak ZIP’i yalnız bu daldan indirin. main DevExpress kaynaklarıdır. Setup.exe, SHA256SUMS.txt, final raporu ve sunum ayrı teslim dosyalarıdır.'),
            ('2. PostgreSQL ve şema','PostgreSQL 18 hizmeti yerelde çalışmalıdır. Standard için gymcore, Demo için gymcore_demo ayrıdır. Kurucu PostgreSQL veya şema oluşturmaz. Yeni kurulumun şeması ve demo hazırlığı README’deki .NET CLI komutlarıyla yapılır. Mevcut veritabanını silmeyin.'),
            ('3. Gizli ayarlar','ConnectionStrings__GymCore ve ConnectionStrings__GymCoreDemo uygun hedefi belirtir. GEMINI_API_KEY kullanıcı ortamında tutulur. Değerleri rapora, ekran görüntüsüne veya GitHub’a eklemeyin. Gemini için internet gerekir.'),
            ('4. Paketi doğrulama','Get-FileHash ile Setup.exe SHA-256 değerini sürümdeki SHA256SUMS.txt dosyasıyla karşılaştırın. Paket Windows x64 ve self-contained .NET 10 içindir. İmzasızdır. Var olan uygulama klasörünün ve aynı adlı kısayolların üzerine yazmaz.'),
            ('Mevcut kurulumun güncellenmesi','Açık uygulamaları kapatın. Önce uygulama klasörünü ve iki kısayolu yedekleyin. Bu, işletme veritabanının silinmesi anlamına gelmez. Şema geçişini yalnız belgelenmiş, yedekli araçla yapın.')], 'setup')
        self.forms('Kurulum pencereleri',[
            ('install','5. Kurulumu başlatma','Setup.exe ilk isteminde kurulacak kullanıcı klasörü açıklanır. Tamam kurulumu başlatır, İptal kapatır. Bu görüntü aynı standart kurucu arayüzünden alınmıştır.'),
            ('complete','6. Kurulumun tamamlanması','Kurucu dosyaları kullanıcı profilindeki Programs/GymCore Standard klasörüne açar ve iki kısayol oluşturur. Tamam ile kapanır. Güncel paketin 354 kurulu dosyası paket içeriğiyle eşleşti.')], 'setupimages')
        self.page('İlk açılış ve masaüstü kısayolları','shortcuts',toc=True)
        self.block('7. Uygulamayı açma','GymCore AI Standard, gymcore hedefini açar. GymCore AI Demo aynı exe’ye --demo argümanını ekler. Terminal penceresi gerekmez. Demo doğrulanamazsa normal veritabanına geri dönülmez.',126)
        self.image('night-installed-demo',258,350)
        self.block('Güncel yerel doğrulama','İki masaüstü kısayolundan gerçek kurulu uygulama açıldı. Tema geçişleri kontrol edildi. Bu bilgisayarda boş hedefe kurulum doğrulandı. Sonuç, yeni bir Windows kurulumunun doğrulandığı anlamına gelmez.',657)
        self.end()
        self.section('6. Sonuç ve teknik değerlendirme',[
            ('Genel değerlendirme','GymCore AI kişi, paket ve sözleşmeyi ayrı tutarak tahsilat ve giriş hakkını izlemeyi sağlar. PostgreSQL ilişkileri ve işlem sınırları geçmiş kayıtları korur. Masaüstü kullanım yerel çalışma için uygundur, başka bilgisayarda PostgreSQL ve gizli ayarlar ayrıca hazırlanmalıdır.'),
            ('Otomatik ve canlı testler','Son uygulama değişikliğinde Release derlemesi 0 hata/uyarı verdi. 95 birim ve 61 PostgreSQL entegrasyon testi geçti. Standard ve Demo’da 86’şar UI işlem eylemi ayrı sentetik şemalarda doğrulandı. Gerçek Gemini yanıtı ve hareketli gösterge ayrıca iki modda test edildi.'),
            ('Testlerin kapsamı','--skip-ai kayıtları AI başarısını kanıtlamaz. Gerçek analiz kanıtları appearance/demo.json ve standard.json içindedir. Normal veritabanında yalnız okuma/açılış kontrolü yapıldı. Üç veritabanının iş satırı özetleri değişmedi.'),
            ('Tercih nedeni ve eksiler','C# ve EF Core açık sözleşmeler ve tip güvenliği sağlar. PostgreSQL tutar ve tarih denetimleri için uygundur. Kurulumun ön hazırlık gerektirmesi ve dış AI hizmetinin erişim/kota bağımlılığı kullanım sınırlarıdır.'),
            ('Akademik sonuç','Teknik ön sürüm, dersin tüm kabul şartlarının tamamlandığı anlamına gelmez. DevExpress istisnası, konu kotası, sınıf sunumu ve öğretim elemanının değerlendirmesi açık kalır.')], 'result')
        self.section('6. Kişisel katkılarım ve kazanımlarım',[
            ('Projede üstlendiğim çalışmalar','Projenin fikir aşamasından teslim hazırlığına kadar gereksinimlerin belirlenmesinde aktif rol aldım. Mimari ve teknoloji seçeneklerinin değerlendirilmesine, dört günlük çalışma planının hazırlanmasına ve iş kurallarının oluşturulmasına katıldım. Üyelik, ödeme ve giriş hakkı arasındaki ayrımın nasıl kurulacağını belirlerken uygulamanın günlük kullanımını esas aldım.'),
            ('Kurulum ve manuel denemeler','PostgreSQL kurulumunu gerçekleştirdim. Uygulamayı manuel olarak denedim ve gördüğüm arayüz sorunlarını, çalışmayan düğmeleri ve iş akışındaki eksikleri bildirdim. Bu bulguların düzeltilmesini takip ettim. Standard ve Demo’nun aynı tasarımı kullanmasını ve gerçek verilerin korunmasını istedim.'),
            ('Öğrendiğim konular','Bu süreçte Clean Architecture ile arayüzün, uygulama servislerinin ve veri erişiminin neden ayrıldığını öğrendim. Nesne tabanlı programlamada kapsüllemenin iş kurallarını nasıl koruduğunu, ilişkisel veritabanında kimlik ve yabancı anahtarların geçmiş kayıtlarla ilişkisini daha iyi anladım. Gemini API entegrasyonu, GitHub sürüm yönetimi ve yazılım testleri hakkında bilgi edindim.'),
            ('Aldığım destek ve değerlendirmem','Kod geliştirme ve teknik dokümantasyon aşamalarında yapay zekâ desteğinden yararlandım. Otomatik test ve belge üretiminde de bu desteği kullandım. Kendi katkımı gereksinim kararları, kurulum, manuel değerlendirme ve düzeltmelerin yönlendirilmesi üzerinden açıklıyorum. Bu çalışma sayesinde bir yazılım projesinin planlama, geliştirme, test ve teslim adımlarının nasıl yönetildiğini gördüm.')], 'personal')
        self.section('7. Kaynaklar',[
            ('Ders belgeleri','Fırat Üniversitesi, YMH219 Nesne Tabanlı Programlama, Donem_Projesi_Foyu.pdf, s. 1-4. NTP-Rapor Dosyası.pdf, rapor örneği, s. 1-4. Kapaktaki üniversite logosu sağlanan rapor örneğinden alınmıştır.'),
            ('Proje kaynakları','GitHub: '+BRANCH+'\nUygulama kaynağı '+SOURCE+'. Master Plan, PROGRESS.md, APPEARANCE.md ve WinFormsSmoke test kayıtları. Şema kaynakları EF Core Configurations ve migration dosyalarıdır.'),
            ('C#, Windows ve veri erişimi','https://learn.microsoft.com/dotnet/desktop/winforms/\nhttps://learn.microsoft.com/ef/core/\nhttps://www.postgresql.org/docs/18/\nhttps://www.npgsql.org/efcore/'),
            ('Gemini, PDF ve lisans kaynakları','https://ai.google.dev/gemini-api/docs\nhttps://www.questpdf.com/license/configuration.html\nhttps://www.devexpress.com/support/eulas/winforms-controls.xml\nLisans koşulları bağımlılıkların Notices dosyalarıyla birlikte değerlendirilir.'),
            ('Görseller ve geliştirme desteği','Arayüz görselleri gerçek uygulama ve kurucu kontrollerinden alınmıştır. Sentetik veriler kullanılmıştır. UML, ER ve Gantt bu projenin kaynaklarına dayanır. OpenAI Codex ve ChatGPT desteğinin kapsamı önsözde açıklanmıştır.')], 'references')
        self.section('Ek A / Zorunlu şartların son kontrolü',[
            ('Teknoloji ve veri','C#, Windows masaüstü, ilişkili PostgreSQL tabloları, CRUD, doğrulama, OOP, arayüzler, koleksiyonlar ve hata yönetimi kaynakta mevcuttur. Visual Studio 2026 kuruludur. Fiilî derleme kanıtı CLI’ye aittir.'),
            ('Rapor ve teslim dosyaları','Kapak, özet, kapsam, teknolojiler, Gantt, beş UML, ER, form görselleri, OOP örnekleri, zorluklar, kurulum, sonuç ve kaynaklar bu rapordadır. Uygulama içi PDF ve Setup.exe teknik ön sürümde bulunur. GitHub, README ve sunum hazırlanmıştır.'),
            ('Karşılanmayan koşul','DevExpress zorunluluğu bu standart WinForms sürümünde karşılanmaz. main ve review/demo-dashboard kaynakları korunur. Öğretim elemanının yazılı istisna onayı olmadan akademik uygunluk tamamlanmış sayılmaz.'),
            ('Doğrulanmamış koşullar','Sınıfta aynı konuyu seçen öğrenci sayısı, sınıf sunumu, öğretim elemanının bireysel katkı değerlendirmesi, yeni Windows temiz kurulum ve 1280×720 çözünürlük/%125 DPI birleşiminin bağımsız kabul testi doğrulanmadı.'),
            ('Kontrol matrisi','Föyün ve şablonun bütün maddeleri docs/report/REPORT.md dosyasında kaynak madde ve kanıtla eşleştirilmiştir. Bu belge güncel teknik teslimi anlatır, eksik akademik onayların yerine geçmez.')], 'checklist')
        self.c.save()
        doc=pymupdf.open(stream=self.buf.getvalue(),filetype='pdf')
        for index,file,page_index,_ in self.diagram_placeholders:
            diagram=pymupdf.open(file)
            doc[index].show_pdf_page(pymupdf.Rect(48,112,547,710),diagram,page_index,clip=pymupdf.Rect(20,130,575,794),keep_proportion=True)
        example=pymupdf.open(OUT/'GymCore-Demo.pdf')
        doc[self.pdf_placeholder].show_pdf_page(pymupdf.Rect(105,263,490,697),example,0)
        for p in doc:
            assert '\ufffd' not in p.get_text()
            for block in p.get_text('blocks'):
                assert block[0]>=0 and block[1]>=0 and block[2]<=p.rect.width+.5 and block[3]<=p.rect.height+.5,(p.number,block)
        return doc


def main():
    args=argparse.ArgumentParser()
    args.add_argument('--student-name')
    args.add_argument('--student-number')
    args.add_argument('--personal-output')
    options=args.parse_args()
    BUILD.mkdir(parents=True,exist_ok=True)
    probe=Report();probe.draw().close()
    public=Report(previous_toc=probe.toc)
    doc=public.draw()
    target=OUT/'GymCore-Final.pdf'
    doc.save(target,garbage=4,deflate=True)
    (BUILD/'report-map.json').write_text(json.dumps({'pages':len(doc),'toc':public.toc,'figures':public.figures},ensure_ascii=False,indent=2),encoding='utf-8')
    for i,page in enumerate(doc):page.get_pixmap(matrix=pymupdf.Matrix(1.7,1.7)).save(BUILD/f'report-{i+1:02}.png')
    if options.personal_output:
        assert options.student_name and options.student_number
        private=Report((options.student_name,options.student_number),public.toc).draw()
        private.save(options.personal_output,garbage=4,deflate=True)
        assert len(private)==len(doc)
        private.close()
    print('Report pages:',len(doc))


if __name__=='__main__':main()
