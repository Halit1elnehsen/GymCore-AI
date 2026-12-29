import fs from 'node:fs/promises';
import path from 'node:path';
import {pathToFileURL} from 'node:url';
import {createHash} from 'node:crypto';
import {FileBlob,PresentationFile} from '@oai/artifact-tool';
const dir=path.resolve('tmp/final-documents');
const source=path.join(dir,'original.pptx');
const {makeSpeakerNotesParagraphs,finalizePresentation}=await import(pathToFileURL(path.join(process.env.SKILL_DIR,'container_tools/artifact_tool_utils.mjs')).href);
const deck=await PresentationFile.importPptx(await FileBlob.load(source));
const records=(await deck.inspect({select:'$.slides[*]',include:['id','index','elements.id','elements.kind','elements.text']})).records;
for(const r of records)for(const e of r.elements??[])deck.delete(e.id);
while(deck.slides.items.length<13)deck.slides.add();
const P='#5C48DB',I='#20213D',M='#5D6278',L='#F1EEFD';
function text(s,name,value,x,y,w,h,size=19,bold=false,color=I){
 const a=s.shapes.add({name,geometry:'textbox',position:{left:x,top:y,width:w,height:h},fill:'none',line:{style:'solid',fill:'none',width:0}});
 a.text=value;a.text.style={fontFamily:'Arial',fontSize:size+'pt',bold,color,wrap:'square',insets:0,verticalAlignment:'top'};return a;
}
function rect(s,name,x,y,w,h,fill=L){return s.shapes.add({name,geometry:'rect',position:{left:x,top:y,width:w,height:h},fill,line:{style:'solid',fill:'#DDD7F5',width:1}})}
function box(s,name,title,body,x,y,w,h){const a=rect(s,name,x,y,w,h);text(s,name+'-heading',title,x+16,y+12,w-32,36,17,true,P);text(s,name+'-body',body,x+16,y+52,w-32,h-58,16);return a;}
function title(s,t,sub,i){s.background.fill='#FFFFFF';text(s,'Title',t,64,52,1150,64,32,true);if(sub)text(s,'Subtitle',sub,64,122,1140,55,18,false,M);text(s,'Footer','GymCore AI / YMH219 / Standard WinForms',64,681,1050,20,10,false,M);text(s,'Page',String(i),1190,681,35,20,10,false,M)}
async function image(s,name,file,x,y,w,h){const bytes=await fs.readFile(file);return s.images.add({name,blob:bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength),contentType:'image/png',alt:name,fit:'contain',position:{left:x,top:y,width:w,height:h}})}
const screen=n=>'docs/report/standard/screens/'+n+'.png';
const notes=[];
let s=deck.slides.items[0];s.background.fill='#F5F3FD';
text(s,'Title','GymCore AI',70,210,1100,115,52,true,P);
text(s,'Subtitle','Spor salonu üyelik ve tahsilat yönetimi',73,333,1100,65,27);
text(s,'Course','YMH219 / Nesne Tabanlı Programlama',73,440,1050,40,18,false,M);
text(s,'Audience','Final proje sunumu / GitHub proje sahibi Halit1elnehsen',73,495,1100,40,17,false,M);
text(s,'Date','29 Aralık 2026',73,554,900,35,17,false,M);
notes.push(['Bir kişinin üyelik hakkı ile ödeme borcunun nasıl ayrı yönetildiğini sorarak başlayın. Güncel uygulama standart WinForms alternatifidir. Öğretim elemanının DevExpress istisnası henüz onaylanmadı.','Final raporu s. 1-5. Donem_Projesi_Foyu.pdf §2.2.']);
s=deck.slides.items[1];title(s,'Günlük salon işlemleri','Üye, paket ve tarihli sözleşme ayrı kayıtlardır',2);
text(s,'Panel heading','İş akışı',64,206,500,42,23,true,P);
text(s,'Scope','Kişi ve paket kayıtları\nÜyelik satışı, yenileme ve iptal\nKısmi/tam tahsilat ve borç\nDondurma ve salon ziyareti\nDashboard, Gemini ve PDF',64,270,520,310,22);
text(s,'Panel heading','İş kuralları',700,206,500,42,23,true,P);
text(s,'Rules','Geçerli üyeliği olan borçlu kişi giriş yapabilir.\n\nDonmuş kişi giriş yapamaz.\n\nGeçmişi olan kayıt silinmez.\n\nPaket değişse de önceki satış korunur.',700,270,500,330,21);
notes.push(['Üye ekranının paket satmadığını vurgulayın. Satış, aktif kişiyle aktif paketi tarihli bir üyelik üzerinden ilişkilendirir. Ödeme üyelik borcunu azaltır.','Final raporu s. 4, 7, 16-23. Domain/Memberships/Membership.cs, Application/Payments/PaymentService.cs.']);
s=deck.slides.items[2];title(s,'Clean Architecture','Tek Windows uygulaması, birbirinden ayrılmış sorumluluklar',3);
const layers=[['Presentation','Ortak formlar, tema, yükleme görünümü'],['Application','Satış, ödeme, ziyaret ve analiz servisleri'],['Domain','Tarih, dondurma ve tutar kuralları'],['Infrastructure','EF Core, PostgreSQL, Gemini ve QuestPDF']];
for(let i=0;i<4;i++){text(s,'layer-title-'+i,layers[i][0],64,213+i*100,310,45,23,true,P);text(s,'layer-body-'+i,layers[i][1],420,213+i*100,790,65,22)}
text(s,'Composition','Program.cs somut bağımlılıkları bağlar. Form her işlemde kısa ömürlü servis kapsamı açar.',64,625,1130,45,17,false,M);
notes.push(['Bir form olayından Application servisine ilerleyin. Domain dosyalarında SQL ve HTTP bulunmadığını açıklayın. Infrastructure dış erişimi uygular.','Final raporu s. 13-14. src/GymCore.Presentation/Program.cs ve MainForm.Run.']);
s=deck.slides.items[3];title(s,'PostgreSQL veri modeli','Altı tablo ve üyelik üzerinden korunan işlem geçmişi',4);
const member=box(s,'members','members','PK id\nfull_name, is_active',65,180,300,150);
const plan=box(s,'plans','membership_plans','PK id\nname, price\nduration_days',915,180,300,150);
const membership=box(s,'memberships','memberships','PK id / FK member_id, plan_id\nstart_date, end_date_exclusive\nagreed_price',460,337,370,150);
const payment=box(s,'payments','payments','FK membership_id\namount, method, paid_at',65,525,300,135);
const freeze=box(s,'freezes','membership_freezes','FK membership_id\nstart_date, end_date_exclusive',460,525,370,135);
const visit=box(s,'checkins','check_ins','FK membership_id\ncheck_in_at, check_out_at',915,525,300,135);
for(const [a,b,from,to] of [[member,membership,'bottom','left'],[plan,membership,'bottom','right'],[membership,payment,'left','top'],[membership,freeze,'bottom','top'],[membership,visit,'right','top']])s.shapes.connect(a,b,{kind:'straight',fromSide:from,toSide:to,line:{style:'solid',fill:P,width:1.5}});
text(s,'Multiplicity','Her ilişki 1 : 0..N',65,362,300,40,18,false,M);
notes.push(['Seçilmiş kolonlar gösterilir. Tam türler ve kısıtlar rapor ER diyagramındadır. Bakiye ve durum hesaplanan değerlerdir. Dondurma uzatma günleri kalıcı kolon değildir.','Final raporu s. 25. docs/design/ER-DIAGRAM.md ve EF Core Configurations.']);
s=deck.slides.items[4];title(s,'Gerçek kodda OOP','Kapsülleme, arayüz ve kalıtım',5);
box(s,'member-code','Member','public bool IsActive\n{ get; private set; }\n\nDeactivate() durumu değiştirir.',64,205,450,200);
const contract=box(s,'contract','IBusinessAnalyst','AnalyzeAsync(metrics, ct)',700,205,500,110);
const adapter=box(s,'adapter','GeminiBusinessAnalyst','IBusinessAnalyst sözleşmesini uygular.\nHTTP ayrıntıları burada kalır.',700,438,500,142);
s.shapes.connect(adapter,contract,{kind:'straight',fromSide:'top',toSide:'bottom',tail:{type:'triangle',width:'med',length:'med'},line:{style:'dashed',fill:P,width:2}});
text(s,'Inheritance','MainForm : Form\n\nIReadOnlyList<T> tip güvenli koleksiyon taşır.\nDomainException kural ihlalini bildirir.',64,450,530,175,20);
notes.push(['Member.IsActive için dışarıdan setter olmadığını gösterin. BusinessAnalysisService arayüz üzerinden çalışır. Domain.IsValidOn iptal, dönem ve dondurma kontrolünü birlikte yapar.','Final raporu s. 13-14. Member.cs, Membership.cs, IBusinessAnalyst.cs, GeminiBusinessAnalyst.cs.']);
s=deck.slides.items[5];title(s,'Dört günlük plan ve sonraki doğrulamalar','Planlanan takvim ile fiilî kayıtlar ayrı gösterilir',6);
for(let j=0;j<4;j++)text(s,'date-'+j,(11+j)+' Ara',580+j*150,200,120,35,20,true,P);
for(const [i,label] of ['T01 Foundation','T02 Core Development','T03 UI & AI Integration','T04 Quality & Release'].entries()){
 text(s,'task-'+i,label,64,270+i*70,480,42,21,true);
 for(let j=0;j<4;j++)rect(s,'slot-'+i+'-'+j,575+j*150,268+i*70,120,32,i===j?P:L);
}
text(s,'Followup','27-29 Aralık kayıtları\nWinForms alternatifi, demo, kurulum, gece modu ve teslim belgeleri',64,580,1140,75,20,false,M);
notes.push(['T04 tarihini tamamlanmış akademik teslim olarak anlatmayın. İlk takvim 11-14 Aralık planıdır. DevExpress koşulu ve son doğrulamalar sonraki kayıtlarda açıkça yer alır.','Final raporu s. 6. Master Plan ve PROGRESS.md.']);
s=deck.slides.items[6];title(s,'Gündüz ve gece görünümü','Standard ve Demo aynı MainForm ve aynı işlevleri kullanır',7);
await image(s,'Gündüz görünümü',screen('light-dashboard'),50,200,580,388);
await image(s,'Gece görünümü',screen('dark-dashboard'),650,200,580,388);
text(s,'Theme-note','Tema tercihi yerelde saklanır. Modların farkı veri kaynağı ve Demo ibaresidir.',64,618,1120,42,19,false,M);
notes.push(['Bu iki görüntü yalıtılmış sentetik testten gelir ve aynı veri setini gösterir. Gerçek Standard ile mevcut Demo’nun sayıları farklı olabilir. Tema düğmesi AI Asistan’ın altındadır.','Final raporu s. 15. docs/verification/APPEARANCE.md.']);
s=deck.slides.items[7];title(s,'Daha az düğme, korunan işlemler','Ana eylemler araç çubuğunda, durum işlemleri açılır menüdedir',8);
text(s,'Primary-actions','Üyeler\nYeni üye / Detaylar / Düzenle / İşlemler\n\nÜyelikler\nYeni üyelik / Yenile / Ödeme al / İşlemler',64,205,620,240,20);
text(s,'History-note','Ödeme ve dondurma geçmişi detay sekmelerinde bulunur. Seçili kişinin detayından yeni üyelik başlatılabilir.',64,489,620,125,21);
await image(s,'Üye detayları',screen('member-details-1'),730,200,500,390);
notes.push(['İşlemler menüsünde sadece uygun durum eylemleri görünür. Pasif kişi için aktifleştirme sunulur. Geçmiş varsa silme reddedilir. Dondurma ve kaldırma aynı anda sunulmaz.','Final raporu s. 16-23. Details.cs, OperationMenus.cs ve Workflows.cs.']);
s=deck.slides.items[8];title(s,'Gemini analizi ve bekleme görünümü','Gerçek API yanıtı, yalnız toplu işletme ölçümleri',9);
text(s,'Analysis-note','İstek boyunca halka döner.\n\nTarih alanları ve düğme kilitlenir.\n\nKişi adı ve iletişim bilgileri gönderilmez.\n\nSonuç yapay olarak geciktirilmez.',64,205,340,395,21);
await image(s,'Gerçek Gemini yanıtı',screen('dark-ai-result'),440,198,790,446);
notes.push(['Analiz düğmesine basınca görünen halkanın gerçek bekleme durumunu gösterdiğini anlatın. Başarı veya hata sonunda kontroller tekrar açılır. Ağ yoksa kayıtlı ekranı tarihsel kanıt olarak tanıtın.','Final raporu s. 24. appearance/demo.json ve standard.json. GeminiBusinessAnalyst.cs.']);
s=deck.slides.items[9];title(s,'PDF çıktısı ve Windows kurulumu','Uygulamanın işletme PDF’si akademik rapordan ayrıdır',10);
await image(s,'Gerçek işletme PDF çıktısı','tmp/final-documents/business-pdf.png',64,190,435,440);
await image(s,'Kurulum istemi',screen('install'),585,205,620,235);
text(s,'Setup-note','Self-contained Windows x64 paketi\n\nPostgreSQL ve bağlantı ayarları ayrıca hazırlanır.\nİki masaüstü kısayolu aynı exe’yi açar.',585,473,620,150,20);
notes.push(['SHA-256 dosyasını gösterin. Paket mevcut klasör/kısayolların üzerine yazmaz. Güncel kurulum 354 dosyayla karşılaştırıldı. Test yeni Windows sanal makinesi testi değildir.','Final raporu s. 26, 28-30. GymCore-Demo.pdf ve Setup.exe teknik ön sürümü.']);
s=deck.slides.items[10];title(s,'Doğrulanan sonuçlar ve açık koşullar','Teknik test başarısı akademik onayın yerine geçmez',11);
text(s,'Panel heading','Doğrulanan',64,205,520,45,24,true,P);
text(s,'Verified','95 birim testi\n61 PostgreSQL entegrasyon testi\nİki modda 86’şar UI işlem eylemi\nGerçek Gemini ve yükleme halkası\nBoş yerel hedefe kurulum',64,276,520,310,22);
text(s,'Panel heading','Açık kalan',700,205,500,45,24,true,P);
text(s,'Open','DevExpress için akademik istisna\nSınıf konu kotası ve sunumu\nBağımsız 1280×720 / %125 DPI\nYeni Windows temiz kurulum\nÖğretim elemanının nihai değerlendirmesi',700,276,500,310,22);
notes.push(['UI regresyon koşuları AI’yi atladı. Gerçek AI kanıtları ayrı appearance kayıtlarındadır. Windows pencere genişliği testi DPI kabulü değildir. Öğretim elemanının DevExpress istisnası henüz yoktur.','Final raporu s. 27, 31, 34. docs/verification/APPEARANCE.md.']);
s=deck.slides.items[11];title(s,'Kişisel katkılarım ve öğrendiklerim','Gereksinim kararları, kurulum ve manuel denemeler',12);
text(s,'Contribution','Gereksinimlere, teknoloji kararlarına ve iş kurallarına katkı sağladım.\n\nPostgreSQL’i kurdum. Uygulamayı manuel test ettim ve bulduğum sorunların düzeltilmesini takip ettim.',64,212,550,310,22);
text(s,'Learning','Clean Architecture ve OOP hakkında bilgi edindim.\n\nİlişkisel veri modeli, API entegrasyonu, GitHub ve test süreçlerini daha iyi anladım.',700,212,500,310,22);
text(s,'AI disclosure','Kod geliştirme, test, arayüz ve teknik dokümantasyonda OpenAI Codex ve ChatGPT desteğinden yararlandım.',64,584,1140,65,18,false,M);
notes.push(['Gereksinim ve manuel test katkınızı somut örnekle anlatın. Kod geliştirmede aldığınız yardımı gizlemeyin. Doğrulanmamış bireysel kodlama geçmişi iddiasında bulunmayın.','Final raporu s. 2, 32. Kullanıcının doğruladığı kişisel katkı beyanı.']);
s=deck.slides.items[12];title(s,'Canlı gösterim ve teslim bağlantıları','Gösterimde yalnız sentetik Demo verilerini kullanın',13);
text(s,'Demo','1. Demo ibaresini ve Dashboard’u göster.\n2. Uygun kişiye üyelik sat, kısmi ödeme al.\n3. Giriş/çıkış ve dondurma kuralını göster.\n4. Gerçek Gemini analizi ve PDF oluştur.\n5. Tema düğmesiyle gece/gündüz değiştir.',64,206,1130,320,24);
text(s,'Repository','github.com/Halit1elnehsen/GymCore-AI\nalternative/standard-winforms',64,566,1140,75,20,false,P);
notes.push(['Mevcut Demo kayıtlarını sunum öncesi inceleyin. Daha önce satılmış kişiye çakışan üyelik oluşturmayın. Gerekirse sadece Demo’da yeni sentetik kişi kullanın. İnternet kesilirse AI başarısı iddiasında bulunmadan kayıtlı kanıtı gösterin.','Final raporu s. 28-34. docs/report/SUNUM.md. https://github.com/Halit1elnehsen/GymCore-AI/tree/alternative/standard-winforms']);
for(let i=0;i<13;i++)deck.slides.items[i].speakerNotes.text=makeSpeakerNotesParagraphs({cues:[notes[i][0]],sources:[notes[i][1]]});
const candidate=path.join(dir,'deck-candidate.pptx');await(await PresentationFile.exportPptx(deck)).save(candidate);
const final=path.join(dir,'validated-reviewed','GymCore-AI-Sunum.pptx');await fs.mkdir(path.dirname(final),{recursive:true});
await finalizePresentation({workspaceDir:process.cwd(),sourcePresentationPath:source,candidatePath:candidate,finalPath:final,requestedSlideCount:13,
 pythonExecutable:process.env.RUNTIME_PYTHON,integrityValidatorPath:path.join(process.env.SKILL_DIR,'container_tools/inspect_presentation_package_integrity.py'),
 layoutValidatorPath:path.join(process.env.SKILL_DIR,'container_tools/inspect_presentation_layout_geometry.py'),layoutArgs:['--expected-slide-size-emu','12192000,6858000','--validate-bullet-geometry','--cover-role','preserve'],
 requiredNativeTableOwnerSlides:[],requiredNativeChartOwnerSlides:[],fontPolicy:{basis:'reference',families:['Arial'],referencePath:source,referenceSha256:createHash('sha256').update(await fs.readFile(source)).digest('hex')},
 verifyArtifactToolImport:true,receiptPath:path.join(dir,'deck-validation-reviewed.json')});
const saved=await PresentationFile.importPptx(await FileBlob.load(final));
for(const [i,slide] of saved.slides.items.entries()){
 const blob=await saved.export({slide,format:'png',scale:1.25});await fs.writeFile(path.join(dir,'slide-'+String(i+1).padStart(2,'0')+'.png'),new Uint8Array(await blob.arrayBuffer()));
}
console.log('13 slides exported and rendered');
