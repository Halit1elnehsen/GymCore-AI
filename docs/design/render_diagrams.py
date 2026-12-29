# Requires reportlab and pymupdf. Run from the repository root.
from pathlib import Path
from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
import pymupdf
for n,f in [('R','arial'),('B','arialbd')]:
    pdfmetrics.registerFont(TTFont(n,'C:/Windows/Fonts/'+f+'.ttf'))
out=Path('docs/design')
def text(s,x,y,size=10,bold=False):
    c.setFillColor('#252647');c.setFont('B' if bold else 'R',size);c.drawString(x,842-y,s)
def header(title,num):
    text('GYMCORE AI / STANDARD WINFORMS',40,34,9,True)
    text(title,40,82,20,True)
    text('Kaynak: alternative/standard-winforms / 7e19f13',40,112,10)
    text('YMH219 / 29 Aralık 2026',40,814,9)
    text(str(num),542,814,9)
def box(x,y,w,h,name,lines=()):
    c.setFillColor('#F4F2FF');c.setStrokeColor('#8270DD');c.setLineWidth(.8)
    c.roundRect(x,842-y-h,w,h,5,fill=1,stroke=1)
    c.setFillColor('#5C48DB');c.rect(x,842-y-27,w,27,fill=1,stroke=0)
    c.setFillColor('white');c.setFont('B',min(10,(w-18)*10/max(1,pdfmetrics.stringWidth(name,'B',10))));c.drawString(x+9,842-y-18,name)
    for i,s in enumerate(lines):text(s,x+9,y+44+i*15,9)
def arrow(points,label='',lx=None,ly=None):
    c.setStrokeColor('#6A59BE');c.setFillColor('#6A59BE');c.setLineWidth(1)
    for a,b in zip(points,points[1:]):c.line(a[0],842-a[1],b[0],842-b[1])
    a,b=points[-2:];dx=b[0]-a[0];dy=b[1]-a[1];mag=(dx*dx+dy*dy)**.5;dx/=mag;dy/=mag
    p=c.beginPath();p.moveTo(b[0],842-b[1]);p.lineTo(b[0]-dx*7+dy*3,842-b[1]+dy*7+dx*3);p.lineTo(b[0]-dx*7-dy*3,842-b[1]+dy*7-dx*3);p.close();c.drawPath(p,fill=1,stroke=0)
    if label:text(label,lx if lx is not None else b[0]+5,ly if ly is not None else b[1]-8,9)
# ER diagram
c=Canvas(str(out/'ER-DIAGRAM.pdf'),pagesize=(595,842))
header('Altı tablonun ER diyagramı',1)
box(40,145,230,143,'members',['PK id : bigint','full_name : varchar(120)','phone, email : nullable','is_active : boolean','created_at : timestamptz'])
box(325,145,230,143,'membership_plans',['PK id : bigint','UK lower(name) : varchar(80)','duration_days : int','price : numeric(12,2)','is_active, created_at'])
box(40,357,230,182,'memberships',['PK id : bigint','FK member_id, plan_id : bigint','plan_name_snapshot : varchar(80)','start_date : date','end_date_exclusive : date','agreed_price : numeric(12,2)','cancelled_at NULL, created_at'])
box(325,357,230,167,'membership_freezes',['PK id : bigint','FK membership_id : bigint','start_date : date','end_date_exclusive : date','reason : varchar(300)','created_at : timestamptz','released_on : date NULL'])
box(40,646,230,121,'payments',['PK id, FK membership_id','amount : numeric(12,2)','method : varchar(20)','paid_at : timestamptz'])
box(325,646,230,106,'check_ins',['PK id, FK membership_id','check_in_at : timestamptz','check_out_at : timestamptz NULL'])
arrow([(155,288),(155,357)],'1 : 0..N',168,325)
arrow([(440,288),(440,321),(294,321),(294,394),(270,394)],'1 : 0..N',319,313)
arrow([(270,459),(325,459)],'1 : 0..N',275,446)
arrow([(155,539),(155,646)],'1 : 0..N',167,593)
arrow([(270,513),(294,513),(294,592),(440,592),(440,646)],'1 : 0..N',354,584)
c.save()
doc=pymupdf.open(out/'ER-DIAGRAM.pdf')
doc[0].get_pixmap(matrix=pymupdf.Matrix(2.5,2.5)).save(out/'ER-DIAGRAM.png')
# Five UML views
c=Canvas(str(out/'UML-Freezing.pdf'),pagesize=(595,842))
header('2.5 Class / Sınıf diyagramı',1)
box(40,153,160,99,'Member',['Id, FullName, IsActive','UpdateContact(), Activate()','Deactivate()'])
box(395,153,160,99,'MembershipPlan',['Id, Name, Price','DurationDays','Update(), Deactivate()'])
box(210,318,175,147,'Membership',['MemberId, PlanId','StartDate, EndDateExclusive','Freezes : IReadOnlyCollection','Freeze(), ReleaseFreeze()','IsValidOn(), Overlaps()'])
box(25,550,176,148,'MembershipFreeze',['StartDate, EndDateExclusive','Reason, CreatedAt','ReleasedOn','ExtensionDays','IsFrozenOn()'])
box(223,550,150,86,'Payment',['MembershipId, Amount','Method, PaidAt'])
box(395,550,175,86,'CheckIn',['MembershipId','CheckInAt, CheckOutAt','Close()'])
arrow([(120,252),(120,285),(250,285),(250,318)],'1 : *',131,275)
arrow([(475,252),(475,285),(345,285),(345,318)],'1 : *',432,275)
arrow([(250,465),(250,505),(113,505),(113,550)],'1 : *',121,532)
arrow([(298,465),(298,550)],'1 : *',304,527)
arrow([(345,465),(345,490),(480,490),(480,550)],'1 : *',486,527)
text('Application servisi üyeyi kilitler, sonra aggregate kuralını çalıştırır.',40,749,11)
text('Infrastructure EF Core ile hem geçmişi hem yeni bitiş tarihini kaydeder.',40,770,10)
c.showPage()
header('2.5 Use Case / Kullanım durumları',2)
c.setStrokeColor('#8270DD');c.rect(194,842-166-550,362,550)
text('GymCore AI',214,194,12,True)
c.circle(85,842-355,12);c.line(85,842-367,85,842-411)
c.line(85,842-380,61,842-397);c.line(85,842-380,109,842-397)
c.line(85,842-411,62,842-439);c.line(85,842-411,108,842-439)
text('Operatör',57,470,11,True)
for i,s in enumerate(['Üye ve durum yönetimi','Paket yönetimi','Üyelik satışı / yenileme','Üyelik dondurma / kaldırma','Ödeme ve borç takibi','Giriş / çıkış','Dashboard ve Gemini analizi','PDF raporu']):
 y=236+i*59
 c.setFillColor('#F4F2FF');c.setStrokeColor('#8270DD');c.ellipse(238,842-y-25,530,842-y+15,fill=1,stroke=1)
 text(s,384-pdfmetrics.stringWidth(s,'R',10)/2,y+8,10)
 c.line(109,842-390,238,842-y-4)
c.showPage()
header('2.5 Activity / Dondurma işlemi',3)
c.setFillColor('#5C48DB');c.circle(298,842-138,5,fill=1,stroke=0)
arrow([(298,143),(298,150)])
box(175,150,245,65,'Üyeliği seç',['Tarih ve nedeni gir'])
box(175,262,245,81,'Kontrol et',['Geçerli üyelik, açık ziyaret yok','Tarih aralığı ve tek dondurma'])
arrow([(298,215),(298,262)])
c.setFillColor('#F4F2FF');c.setStrokeColor('#8270DD')
p=c.beginPath();p.moveTo(298,842-374);p.lineTo(420,842-425);p.lineTo(298,842-476);p.lineTo(175,842-425);p.close();c.drawPath(p,fill=1,stroke=1)
text('Geçerli ve çakışmasız mı?',234,428,10)
arrow([(298,343),(298,374)])
box(40,540,218,80,'Reddet',['Açıklamayı göster','Hiçbir kayıt değişmez'])
box(337,540,218,80,'Dondur',['Geçmiş + uzatma aynı işlemde','Commit'])
arrow([(175,425),(149,425),(149,540)],'Geçersiz / çakışma',45,492)
arrow([(420,425),(446,425),(446,540)],'Geçerli',455,492)
arrow([(149,620),(149,650),(298,650),(298,661)])
c.setStrokeColor('#5C48DB');c.circle(298,842-670,9,fill=0,stroke=1)
c.setFillColor('#5C48DB');c.circle(298,842-670,5,fill=1,stroke=0)
c.line(446,842-620,446,842-650);c.line(446,842-650,298,842-650)
text('Erken kaldırmada kullanılmayan uzatma geri alınır.',40,708,11)
text('Dondurma sona erince giriş engeli otomatik kalkar.',40,731,11)
c.showPage()
header('2.5 Sequence / İşlem sırası',4)
names=['Operatör','Form','MembershipService','Repository / UoW','PostgreSQL']
xs=[66,172,285,405,526]
for x,n in zip(xs,names):
 box(x-48,160,96,38,n)
 c.setDash(3,3);c.line(x,842-205,x,842-686);c.setDash()
for a,b,y,label in [(0,1,252,'Dondur'),(1,2,303,'FreezeAsync'),(2,3,354,'Üyeyi kilitle'),(3,4,405,'SELECT FOR UPDATE'),(2,3,458,'Kontrol + kaydet'),(3,4,510,'INSERT + UPDATE'),(4,3,563,'Commit sonucu'),(3,2,606,'Sonuç'),(2,1,649,'Başarılı dönüş')]:
 arrow([(xs[a],y),(xs[b],y)],label,min(xs[a],xs[b])+4,y-10)
text('Form başarılı dönüşten sonra listeyi yeniden sorgular.',40,726,10)
text('Başarısız kontrolde işlem geri alınır. Kapsam kısa ömürlüdür.',40,750,10)
c.showPage()
header('2.5 Interaction / Nesnelerin işbirliği',5)
box(40,180,160,70,'Operatör',['1. Dondur'])
box(395,180,160,70,'MainForm',['2. FreezeAsync'])
box(395,410,160,82,'MembershipService',['3. Üye kilidi ve kurallar','4. Aggregate güncelle'])
box(40,410,160,82,'Membership',['Freezes geçmişi','Yeni bitiş tarihi'])
box(215,645,165,70,'PostgreSQL',['5. Atomik kayıt'])
arrow([(200,215),(395,215)],'1',291,202)
arrow([(475,250),(475,410)],'2',484,331)
arrow([(395,448),(200,448)],'3–4',286,435)
arrow([(475,492),(475,596),(298,596),(298,645)],'5',365,584)
arrow([(380,680),(566,680),(566,448),(555,448)],'Sonuç',493,668)
text('5. bağlantı Infrastructure / UnitOfWork üzerinden kalıcılığı özetler.',40,744,10)
text('Domain doğrudan veritabanı çağırmaz. Form güncel sorguları okur.',40,767,10)
c.save()

# Readable plan and actual follow-up, kept separate.
c=Canvas(str(out/'GANTT.pdf'),pagesize=(595,842))
header('2.2 Gantt / Plan ve izleyen çalışmalar',1)
for j in range(4):text(str(11+j)+' Ara',285+j*64,180,10,True)
for i,label in enumerate(['T01 Foundation','T02 Core Development','T03 UI & AI Integration','T04 Quality & Release']):
 y=225+i*52;text(label,40,y,11,True)
 for j in range(4):
  c.setFillColor('#5C48DB' if i==j else '#EEEAFB');c.rect(280+j*64,842-y-5,53,22,fill=1,stroke=0)
text('Onaylı plan: 11-14 Aralık. Takvim, fiili tamamlanma iddiası değildir.',40,470,11)
text('İzleyen doğrulama kayıtları',40,523,14,True)
for i,(date,label) in enumerate([
 ('13 Aralık','T04 kabul kapısı lisans/teslim koşulları nedeniyle açık kaldı.'),
 ('27 Aralık','Yalıtılmış demo ve teslim hazırlıkları kayda geçti.'),
 ('29 Aralık','WinForms alternatifi, ortak arayüz ve iş akışları doğrulandı.'),
 ('29 Aralık','Gece modu, AI geri bildirimi ve son belgeler güncellendi.')]):
 y=565+i*48;text(date,40,y,10,True);text(label,118,y,9.5)
text('Esas: Master Plan, PROGRESS.md ve kaynak kontrol geçmişi.',40,787,9)
c.save()
