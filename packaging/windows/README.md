# Windows kurulum paketi için ikon bağlantısı

Bu klasör, ileride hazırlanacak WiX/Burn Setup.exe paketinin mevcut ikon hazırlığıdır. Tam kurulum projesi, MSI veya Setup.exe değildir. Uygulamanın DevExpress dağıtım hakkı ve son Release derlemesi doğrulanmadığından paket oluşturulmadı/kurulmadı. Yeni bir paketleme aracı yüklenmedi.

Tek özgün varlık `src/GymCore.Presentation/Resources/GymCore-AI.ico` dosyasıdır. Uygulama MSBuild bağlantısı `build/GymCore.Branding.props`; WiX kaynak bağlantısı `GymCore.Branding.wxi` dosyasındadır. İkisi de aynı dosyaya gider. Kullanıcı 22.12.2026 tarihinde bu ikonu resmî uygulama logosu olarak verdi.

## Setup.exe ve Denetim Masası

Yetkili MSI ve Burn projesi hazırlanırken Bundle kaynak dosyasının `Wix` öğesi altında ortak bağlantı eklenir; mevcut `Bundle` öğesine aşağıdaki ikon niteliği eklenir:

```xml
<?include GymCore.Branding.wxi?>
<!-- Diğer Bundle öznitelikleri ve paket zinciri kurulum projesince sağlanır. -->
<Bundle IconSourceFile="$(var.GymCoreIconPath)">
  <!-- Yetkili bootstrapper application ve MSI chain -->
</Bundle>
```

MSI kaynak dosyasındaki `Package` öğesi içine `<?include GymCore.MsiBranding.wxi?>` eklenir. Bu include, `Icon` ve `ARPPRODUCTICON` tanımlarını ekleyerek Yüklü Uygulamalar simgesini aynı varlığa bağlar. Kurulumla oluşturulacak uygulama kısayoluna `Icon="GymCoreAI.ico" IconIndex="0"` verilir. `GymCoreIconPath` derleme değişkeniyle açıkça geçiliyorsa her iki pakette aynı dosya sağlanmalıdır.

Bu küçük kaynak parçaları tam paket yerine geçmez; `Bundle` örneği tek başına derlenebilir kurulum değildir. Gerçek Setup.exe ikonu, kurulum kısayolu ve Yüklü Uygulamalar görünümü paket derlemesi ve temiz kurulum sırasında ayrıca test edilmelidir.

Kaynaklar: [WiX Bundle / IconSourceFile](https://docs.firegiant.com/wix/schema/wxs/bundle/), [WiX Icon](https://docs.firegiant.com/wix/schema/wxs/icon/).
