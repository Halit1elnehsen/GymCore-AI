using GymCore.Presentation;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.InteropServices;
using System.Globalization;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Attendance;

partial class Smoke
{
    [DllImport("user32")] static extern IntPtr GetActiveWindow();
    [DllImport("user32")] static extern IntPtr GetDlgItem(IntPtr window,int id);
    [DllImport("user32")] static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr w,string text);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int count);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,System.Text.StringBuilder text,int count);
    delegate bool EnumProc(IntPtr child,IntPtr data);
    [DllImport("user32")] static extern bool EnumChildWindows(IntPtr parent,EnumProc proc,IntPtr data);
    [DllImport("user32")] static extern int GetDlgCtrlID(IntPtr hwnd);
    [DllImport("user32")] static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
    static IEnumerable<Control> All(Control c)=>c.Controls.Cast<Control>().SelectMany(x=>All(x).Prepend(x));
    [STAThread]
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.CurrentUICulture=new CultureInfo("tr-TR");
        ApplicationConfiguration.Initialize();
        Environment.SetEnvironmentVariable("GEMINI_API_KEY",Environment.GetEnvironmentVariable("GEMINI_API_KEY",EnvironmentVariableTarget.User));
        var flags=args.Skip(1).ToArray();
        if(args.Length<1 || flags.Distinct().Count()!=flags.Length ||
            flags.Any(x=>x is not ("--standard" or "--skip-ai" or "--ai-only" or "--details-only" or "--appearance-only")) ||
            flags.Contains("--skip-ai") && flags.Contains("--ai-only"))
            throw new ArgumentException("Expected evidence folder and optional --standard, --skip-ai or --ai-only/--details-only.");
        var demoMode=!flags.Contains("--standard");
        var skipAi=flags.Contains("--skip-ai");
        var aiOnly=flags.Contains("--ai-only");
        var detailsOnly=flags.Contains("--details-only");
        var appearanceOnly=flags.Contains("--appearance-only");
        var preference=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GymCore","appearance.txt");
        var oldPreference=File.Exists(preference)?File.ReadAllBytes(preference):null;
        bool spinnerVerified=false;
        bool aiVerified=false;
        Console.WriteLine(demoMode?"DEMO UI / isolated schema":"STANDARD UI / isolated schema");
        var dir=Path.GetFullPath(args[0]);
        Directory.CreateDirectory(dir);
        if(File.Exists(Path.Combine(dir,"example.pdf")))throw new IOException("Use a new evidence folder.");
        var db=DemoSandbox.CreateAsync().GetAwaiter().GetResult();
        try
        {
            db.SeedAsync().GetAwaiter().GetResult();
            using var f=new MainForm(db.Provider.GetRequiredService<IServiceScopeFactory>(),demoMode);
            f.Size=new Size(1280,720);
            bool pass=false;
            var verifiedActions=new List<string>();
            f.Shown+=async (_,_)=>{
                var busy=typeof(MainForm).GetField("busy",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
                async Task Wait(){
                    for(int i=0;i<600 && (bool)busy.GetValue(f)!;i++)await Task.Delay(100);
                    if((bool)busy.GetValue(f)!)throw new Exception("Timeout");
                    await Task.Delay(120);
                }
                string? expected=null,unexpected=null;
                Action<Form>? configure=null;
                string? afterSave=null;
                string? saleMode=null;
                void Snap(string name,Form? form=null){
                    form??=f;
                    using var pic=new Bitmap(form.Width,form.Height);
                    if(appearanceOnly && form==f){
                        form.Activate();form.Update();
                        using var graphics=Graphics.FromImage(pic);
                        graphics.CopyFromScreen(form.Left,form.Top,0,0,form.Size);
                    }else form.DrawToBitmap(pic,form.ClientRectangle with {Width=form.Width,Height=form.Height});
                    pic.Save(Path.Combine(dir,name+".png"));
                }
                using var timer=new System.Windows.Forms.Timer{Interval=200};
                timer.Tick+=(_,_)=>{
                    var form=System.Windows.Forms.Application.OpenForms.Cast<Form>().LastOrDefault();
                    if(form!=null && form!=f && form.Visible){
                        var mode=expected;expected=null;
                        if(mode==null){unexpected="Unexpected dialog";form.Close();return;}
                        if(mode=="member-sale"){
                            expected=saleMode;
                            Snap("member-details-sale",form);
                            All(form).OfType<Button>().Single(x=>x.Text=="Yeni üyelik").PerformClick();
                            return;
                        }
                        if(mode is "history" or "freeze-history" or "member-details" or "membership-details" or "member-details-passive"){
                            var tabs=All(form).OfType<TabControl>().Single();
                            var chosen=mode=="history"?"Ödeme geçmişi":mode=="freeze-history"?"Dondurma geçmişi":null;
                            if(chosen!=null)tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(x=>x.Text==chosen);
                            if(mode is "member-details" or "membership-details" or "member-details-passive"){
                                foreach(TabPage tab in tabs.TabPages){tabs.SelectedTab=tab;Snap(mode+"-"+tab.TabIndex,form);}
                            }else {
                                Snap(mode,form);
                                if(mode=="history" && form.Text.Contains("Üye 15"))Snap("payment-history",form);
                            }
                            if(mode=="member-details-passive"){
                                Require(!All(form).OfType<Button>().Single(x=>x.Text=="Yeni üyelik").Enabled);
                                Require(All(form).OfType<Label>().Any(x=>x.Text.Contains("Üye pasif")));
                            }
                            All(form).OfType<Button>().Single(x=>x.Text=="Kapat").PerformClick();return;
                        }
                        configure?.Invoke(form);
                        Snap(mode,form);
                        var b=form.Controls.OfType<Button>().First(x=>x.Text==(mode=="cancel"?"Vazgeç":"Kaydet"));
                        if(mode!="cancel")expected=afterSave;
                        b.PerformClick();
                        return;
                    }
                    var h=GetActiveWindow();
                    if(h==0||h==f.Handle||Control.FromHandle(h)!=null)return;
                    if(expected=="no" && GetDlgItem(h,7)!=0){expected=null;SendMessage(GetDlgItem(h,7),245,0,0);return;}
                    if(expected=="yes" && GetDlgItem(h,6)!=0){expected=afterSave;SendMessage(GetDlgItem(h,6),245,0,0);return;}
                    if(expected=="pdf" && GetDlgItem(h,1)!=0){
                        IntPtr input=0;
                        EnumChildWindows(h,(child,_)=>{var name=new System.Text.StringBuilder(128);GetClassName(child,name,128);if(GetDlgCtrlID(child)==1001 && name.ToString()=="Edit")input=child;return true;},0);
                        if(input==0)return;
                        if(SendMessage(input,12,0,Path.Combine(dir,"example.pdf"))==0)return;
                        expected=null;PostMessage(GetDlgItem(h,1),245,0,0);return;
                    }
                    var acknowledge=GetDlgItem(h,1);
                    if(acknowledge==0)acknowledge=GetDlgItem(h,2);
                    if(acknowledge!=0){
                        if(expected?.StartsWith("notice:")==true){
                            var fragments=new List<string>();
                            EnumChildWindows(h,(child,_)=>{
                                var buffer=new System.Text.StringBuilder(2000);
                                GetWindowText(child,buffer,buffer.Capacity);
                                fragments.Add(buffer.ToString());return true;
                            },0);
                            if(!string.Join(" ",fragments).Contains(expected[7..]))unexpected="Wrong explanation";
                            expected=null;
                        }else {
                            var safeText=new List<string>();
                            EnumChildWindows(h,(child,_)=>{
                                var value=new System.Text.StringBuilder(2000);
                                GetWindowText(child,value,value.Capacity);safeText.Add(value.ToString());return true;
                            },0);
                            unexpected="Application warning: "+string.Join(" ",safeText);
                        }
                        SendMessage(acknowledge,245,0,0);
                    }
                };

                async Task Click(string button,string? mode=null,Action<Form>? setup=null,string? notice=null){
                    Console.WriteLine(button+" "+mode);
                    expected=mode;configure=setup;afterSave=notice;
                    All(f).OfType<Button>().Single(b=>b.Text==button).PerformClick();
                    await Wait();
                    if(expected!=null||unexpected!=null)throw new Exception(unexpected??"Dialog missing: "+expected);
                    verifiedActions.Add(button+(mode is null?"":" / "+mode));
                }
                async Task SearchMembers(){
                    await Task.Delay(600);
                    await Wait();
                    verifiedActions.Add("Üye arama / otomatik");
                }
                Button OperationsButton()=>All(f).OfType<Button>().Single(x=>x.AccessibleName=="İşlemler");
                async Task Menu(string text,string? mode=null,Action<Form>? setup=null,string? notice=null){
                    expected=mode;configure=setup;afterSave=notice;
                    var opener=OperationsButton();
                    opener.PerformClick();
                    await Wait();
                    var menu=opener.ContextMenuStrip!;
                    Require(menu.Visible);
                    var item=menu.Items.OfType<ToolStripMenuItem>().Single(x=>x.Text==text&&x.Enabled&&x.Available);
                    using(var picture=new Bitmap(menu.Width,menu.Height)){
                        menu.DrawToBitmap(picture,new Rectangle(0,0,menu.Width,menu.Height));
                        picture.Save(Path.Combine(dir,"menu-"+typeof(MainForm).GetField("page",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(f)+"-"+text+".png"));
                    }
                    Console.WriteLine("İşlemler / "+text+" "+mode);
                    item.PerformClick();
                    await Wait();
                    if(expected!=null||unexpected!=null)throw new Exception(unexpected??"Menu dialog missing: "+expected);
                    verifiedActions.Add("İşlemler / "+text+(mode is null?"":" / "+mode));
                }
                async Task MenuState(string[] present,string[] absent){
                    var opener=OperationsButton();opener.PerformClick();await Wait();
                    var menu=opener.ContextMenuStrip!;
                    var names=menu.Items.OfType<ToolStripMenuItem>().Where(x=>x.Available&&x.Enabled).Select(x=>x.Text).ToArray();
                    Require(present.All(names.Contains)&&absent.All(x=>!names.Contains(x)));
                    menu.Close();
                    verifiedActions.Add("Duruma uygun İşlemler menüsü");
                }
                async Task MemberSale(string mode){
                    saleMode=mode;
                    await Click("Üye detayları","member-sale");
                }
                async Task PaymentHistory(){
                    if(All(f).OfType<Button>().Any(x=>x.Text=="Ödeme detayları"))
                        await Click("Ödeme detayları","history");
                    else await Menu("Üyelik detayları","history");
                }
                DataGridView Grid()=>All(f).OfType<DataGridView>().Single();
                void SelectRow<T>(Func<T,bool> match)=>Grid().CurrentCell=Grid().Rows.Cast<DataGridViewRow>().First(r=>r.Tag is T t&&match(t)).Cells[0];
                void Require(bool ok){if(!ok)throw new Exception("State assertion failed");}
                try{
                    await Wait();
                    if(appearanceOnly){
                        timer.Start();
                        bool WasDark()=>All(f).OfType<Button>().Any(x=>x.Text=="Gündüz modu");
                        bool initial=WasDark();
                        if(initial)await Click("Gündüz modu");
                        await Click("Genel Bakış");Snap("light-dashboard");
                        await Click("Gece modu");Require(WasDark());Snap("dark-dashboard");
                        foreach(var route in new[]{"Üyeler","Paketler","Üyelikler","Ödemeler","Giriş / Çıkış","AI Asistan"}){
                            await Click(route);Snap("dark-"+route.Replace(" / ","-"));
                            foreach(var grid in All(f).OfType<DataGridView>()){
                                Require(grid.BackgroundColor.GetBrightness()<.3f);
                                Require(grid.DefaultCellStyle.ForeColor.GetBrightness()>.7f);
                                Require(grid.Rows.Cast<DataGridViewRow>().All(r=>r.Cells[0].InheritedStyle.BackColor.GetBrightness()<.3f));
                            }
                        }
                        await Click("Üyeler");await Click("Üye detayları","member-details");
                        await MenuState(["Pasife al","Sil"],["Aktifleştir"]);
                        await Click("Üyelikler");await Menu("Üyelik detayları","membership-details");
                        await Click("AI Asistan");
                        var dates=All(f).OfType<DateTimePicker>().ToArray();
                        dates[0].Value=dates[1].Value.AddDays(1);
                        await Click("Analiz oluştur");
                        Require(All(f).OfType<Label>().Any(x=>x.Text.Contains("geçerli bir aralık")));
                        Require(!All(f).Any(x=>x.GetType().Name=="AnalysisProgress"&&x.Visible));
                        dates[0].Value=dates[1].Value.AddDays(-29);
                        using var observer=new System.Windows.Forms.Timer{Interval=100};
                        int firstFrame=-1; bool advanced=false,disabled=false;int observations=0;
                        observer.Tick+=(_,_)=>{
                            var progress=All(f).FirstOrDefault(x=>x.GetType().Name=="AnalysisProgress"&&x.Visible);
                            if(progress==null)return;
                            int frame=(int)progress.GetType().GetProperty("Frame")!.GetValue(progress)!;
                            if(firstFrame<0)firstFrame=frame;else advanced|=frame>firstFrame;
                            disabled=All(f).OfType<Button>().Any(x=>x.Text=="Analiz ediliyor…"&&!x.Enabled)&&dates.All(x=>!x.Enabled);
                            if(++observations==4)Snap("dark-ai-loading");
                        };
                        observer.Start();await Click("Analiz oluştur");observer.Stop();
                        Require(All(f).OfType<RichTextBox>().Single().Text.Contains("BULGULAR"));
                        Require(advanced&&disabled);
                        Require(!All(f).Any(x=>x.GetType().Name=="AnalysisProgress"&&x.Visible));
                        Require(All(f).OfType<Button>().Any(x=>x.Text=="Analiz oluştur"&&x.Enabled)&&dates.All(x=>x.Enabled));
                        var stopped=All(f).Single(x=>x.GetType().Name=="AnalysisProgress");
                        int lastFrame=(int)stopped.GetType().GetProperty("Frame")!.GetValue(stopped)!;
                        await Task.Delay(200);
                        Require(lastFrame==(int)stopped.GetType().GetProperty("Frame")!.GetValue(stopped)!);
                        spinnerVerified=true;aiVerified=true;Snap("dark-ai-result");
                        await Click("Gündüz modu");Snap("light-ai-result");
                        if(initial)await Click("Gece modu");
                        pass=true;return;
                    }
                    if(aiOnly){
                        timer.Start();
                        await Click("AI Asistan");await Click("Analiz oluştur");
                        Require(All(f).OfType<RichTextBox>().Single().Text.Contains("BULGULAR"));
                        Snap("ai");aiVerified=true;pass=true;return;
                    }
                    if(detailsOnly){
                        timer.Start();
                        await Click("Üyeler");await Click("Üye detayları","member-details");
                        await Menu("Pasife al","yes");
                        await Click("Üye detayları","member-details-passive");
                        await Menu("Aktifleştir","yes");
                        await Click("Üyelikler");await Menu("Üyelik detayları","membership-details");
                        await Click("Ödemeler");await Click("Ödeme detayları","history");
                        pass=true;return;
                    }
                    // Both windows receive the same synthetic provider. Only the mode label may differ.
                    using(var peer=new MainForm(db.Provider.GetRequiredService<IServiceScopeFactory>(),!demoMode))
                    {
                        peer.Size=f.Size;
                        peer.Show();
                        await Task.Delay(400);
                        for(int i=0;i<600 && (bool)busy.GetValue(peer)!;i++)await Task.Delay(100);
                        var load=typeof(MainForm).GetMethod("LoadPage",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
                        string Normalize(string text)=>text.Replace("SENTETİK DEMO","MODE").Replace("SALON YÖNETİMİ","MODE")
                            .Replace("Demo • Sentetik kayıtlar","MODE").Replace("Salon yönetimi","MODE");
                        string[] Snapshot(Form form)=>All(form).Select(c=>string.Join("|",
                            c.GetType().FullName,c.Bounds,c.BackColor.ToArgb(),c.ForeColor.ToArgb(),
                            c.Font.ToString(),c.Enabled,c.Visible,c.TabIndex,Normalize(c.Text),
                            c is DataGridView grid?string.Join("/",grid.Rows.Cast<DataGridViewRow>()
                                .Select(r=>string.Join(",",r.Cells.Cast<DataGridViewCell>().Select(x=>x.Value)))):"")).ToArray();
                        string[] routes=["dashboard","members","plans","subscriptions","payments","visits","ai"];
                        for(int index=0;index<routes.Length;index++)
                        {
                            await (Task)load.Invoke(f,[index])!;
                            await (Task)load.Invoke(peer,[index])!;
                            await Task.Delay(200);
                            for(int settle=0;settle<20 && !Snapshot(f).SequenceEqual(Snapshot(peer));settle++)
                                await Task.Delay(100);
                            var first=Snapshot(f);var second=Snapshot(peer);
                            if(!first.SequenceEqual(second)){
                                var differences=first.Zip(second).Where(pair=>pair.First!=pair.Second).Take(5);
                                foreach(var difference in differences) Console.WriteLine(difference);
                                throw new Exception("Mode parity failed on "+routes[index]);
                            }
                            var expectedPrimary=index switch {
                                1=>new[]{"Yeni üye","Üye detayları","Düzenle","İşlemler ▾"},
                                2=>new[]{"Yeni paket","Düzenle","İşlemler ▾"},
                                3=>new[]{"Yeni üyelik","Üyeliği yenile","Ödeme al","İşlemler ▾"},
                                4=>new[]{"Ödeme al","Ödeme detayları"}, _=>null };
                            if(expectedPrimary!=null){
                                var toolField=typeof(MainForm).GetField("tools",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
                                var toolbar=(Control)toolField.GetValue(f)!;
                                Require(toolbar.Controls.OfType<Button>().Select(b=>b.Text).SequenceEqual(expectedPrimary));
                            }
                            Snap("same-"+routes[index]+"-"+(demoMode?"demo":"standard"),f);
                            Snap("same-"+routes[index]+"-"+(demoMode?"standard":"demo"),peer);
                        }
                        peer.Close();
                        await (Task)load.Invoke(f,[0])!;
                        Console.WriteLine("Mode parity: seven pages, identical controls, data and styling.");
                    }
                    timer.Start();
                    foreach(int width in new[]{880,1100,1280,1380,1920}){
                        f.Size=new Size(width,width==1920?1080:width==1380?820:720);
                        await Task.Delay(250);
                        var tiles=All(f).Where(c=>c.GetType().Name=="Tile").ToArray();
                        Require(tiles.Length==10 && tiles.All(c=>c.Width>0 && c.Right<=c.Parent!.Width));
                        var view=(Panel)tiles[0].Parent!.Parent!;
                        Console.WriteLine($"{width}: {view.Size} client {view.ClientSize} child {tiles[0].Parent!.Bounds} horizontal {view.HorizontalScroll.Visible}");
                        Snap("dashboard-"+width);
                        Require(!view.HorizontalScroll.Visible);
                        view.AutoScrollPosition=new Point(0,view.VerticalScroll.Maximum);
                        await Task.Delay(100);
                        Snap("tables-"+width);
                        view.AutoScrollPosition=Point.Empty;
                    }
                    f.Size=new Size(1280,720);
                    await Task.Delay(150);
                    Snap("dashboard");
                    await Click("Aylık gelir");Snap("income");await Click("Haftalık giriş");
                    await Click("Üyeliği yenile","cancel");
                    await Click("Hızlı giriş");await Click("Genel Bakış");
                    await Click("Üyeler");Require(Grid().Rows.Count==15);Snap("members");
                    await Click("Üye detayları","member-details");
                    await Click("Üyeler");
                    All(f).OfType<TextBox>().Single().Text="Üye 15";
                    await SearchMembers();Require(Grid().Rows.Count==1);
                    All(f).OfType<TextBox>().Single().Clear();
                    await SearchMembers();Require(Grid().Rows.Count==15);
                    await Click("Yeni üye","member-new",d=>d.Controls.OfType<TextBox>().First().Text="Sentetik Deneme");
                    Require(Grid().Rows.Count==16);
                    SelectRow<MemberDto>(x=>x.FullName=="Sentetik Deneme");
                    await Click("Düzenle","member-edit",d=>d.Controls.OfType<TextBox>().First().Text="Sentetik Güncel");
                    SelectRow<MemberDto>(x=>x.FullName=="Sentetik Güncel");
                    await Menu("Pasife al","yes");SelectRow<MemberDto>(x=>x.FullName=="Sentetik Güncel"&&!x.IsActive);
                    await MenuState(["Aktifleştir","Sil"],["Pasife al"]);
                    Require(All(f).OfType<Label>().Any(x=>x.Text.Contains("zaten pasif")));
                    async Task FilterMembers(int index){
                        All(f).OfType<ComboBox>().Single(x=>x.AccessibleName=="Üye durumu filtresi").SelectedIndex=index;
                        await Wait();
                        verifiedActions.Add("Üye filtresi / "+index);
                    }
                    await FilterMembers(2);Require(Grid().Rows.Count==1);Snap("members-passive");
                    await Menu("Aktifleştir","yes");Require(Grid().Rows.Count==0);
                    await FilterMembers(1);Require(Grid().Rows.Count==16);
                    SelectRow<MemberDto>(x=>x.FullName=="Sentetik Güncel"&&x.IsActive);
                    await Menu("Pasife al","yes");Require(Grid().Rows.Count==15);
                    await FilterMembers(2);Require(Grid().Rows.Count==1);
                    All(f).OfType<TextBox>().Single().Text="Bulunmayan isim";
                    await SearchMembers();Require(Grid().Rows.Count==0);
                    All(f).OfType<TextBox>().Single().Clear();
                    await SearchMembers();Require(Grid().Rows.Count==1);
                    await FilterMembers(0);
                    SelectRow<MemberDto>(x=>x.FullName=="Sentetik Güncel"&&!x.IsActive);
                    await Menu("Sil","no");Require(Grid().Rows.Count==16);
                    await Menu("Sil","yes");Require(Grid().Rows.Count==15);
                    SelectRow<MemberDto>(x=>x.FullName=="Demo Üye 01");
                    await Menu("Sil","notice:geçmiş işlem kayıtları");
                    Require(Grid().Rows.Count==15);
                    await Click("Paketler");Snap("plans");
                    await Click("Yeni paket","plan-new",d=>{d.Controls.OfType<TextBox>().First().Text="Örnek paket";d.Controls.OfType<NumericUpDown>().Last().Value=750;});
                    SelectRow<PlanDto>(x=>x.Name=="Örnek paket");await Click("Düzenle","plan-edit",d=>d.Controls.OfType<NumericUpDown>().Last().Value=800);
                    SelectRow<PlanDto>(x=>x.Price==800);await Menu("Pasife al","yes");SelectRow<PlanDto>(x=>x.Price==800&&!x.IsActive);
                    await Menu("Sil","yes");Require(Grid().Rows.Count==3);
                    await Click("Üyelikler");Snap("subscriptions");
                    await Menu("Üyelik detayları","membership-details");
                    await Click("Yeni üyelik","cancel");await Click("Üyeliği yenile","cancel");
                    SelectRow<MembershipDto>(x=>x.Status=="Upcoming");await Menu("İptal et","yes");
                    SelectRow<MembershipDto>(x=>x.Status=="Cancelled");
                    await Click("Üyeler");SelectRow<MemberDto>(x=>x.FullName.EndsWith("15"));
                    await MemberSale("sale");SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15"));
                    await Click("Ödeme al","zero-payment",d=>d.Controls.OfType<NumericUpDown>().Single().Value=0,"notice:sıfır");
                    await Click("Ödeme al","payment",d=>d.Controls.OfType<NumericUpDown>().Single().Value=350);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.AgreedPrice-x.Balance==350);
                    await Click("Ödemeler");Snap("payments");SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15"));
                    await PaymentHistory();await Click("Ödeme al","full-payment",d=>d.Controls.OfType<ComboBox>().Single().SelectedIndex=1);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Balance==0);
                    await Click("Ödeme al","notice:kalan borcu yok");
                    await Click("Genel Bakış");
                    Require(All(f).Any(x=>x.AccessibleName=="Aylık tahsilat 21.900 ₺"));
                    await Click("Üyelikler");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("04"));
                    await Menu("Dondur","freeze-open-visit",d=>d.Controls.OfType<TextBox>().Single().Text="Ara","notice:şu anda içeride");
                    SelectRow<MembershipDto>(x=>x.Status=="Cancelled");
                    await Click("Ödeme al","notice:İptal edilmiş");
                    await MenuState(["Üyelik detayları"],["Dondur"]);
                    Grid().CurrentCell=null;
                    await Click("Ödeme al","notice:Önce tablodan");
                    await Click("Üyelikler");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Status=="Active");
                    var originalEnd=((MembershipDto)Grid().CurrentRow!.Tag!).EndDateExclusive;
                    await Menu("Dondur","freeze-invalid",null,"notice:dondurma nedeni");
                    await Menu("Dondur","freeze",d=>d.Controls.OfType<TextBox>().Single().Text="Sentetik seyahat");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Status=="Frozen");
                    Require(((MembershipDto)Grid().CurrentRow!.Tag!).EndDateExclusive==originalEnd.AddDays(7));
                    await Menu("Üyelik detayları","freeze-history");
                    await Click("Genel Bakış");Snap("dashboard-frozen");
                    var frozenChart=All(f).Single(c=>c.AccessibleName=="Üyelik durumları");
                    Require(frozenChart!=null);
                    await Click("Giriş / Çıkış");
                    var frozenPick=All(f).OfType<ComboBox>().Single();
                    frozenPick.SelectedIndex=frozenPick.Items.Cast<string>().ToList().FindIndex(x=>x.Contains("Üye 15"));
                    await Click("Giriş yap","notice:Üyelik dondurulmuş");
                    await Click("Üyelikler");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Status=="Frozen");
                    await MenuState(["Üyelik detayları"],["Dondur"]);
                    await Menu("Dondurmayı kaldır","yes");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Status=="Active");
                    Require(((MembershipDto)Grid().CurrentRow!.Tag!).EndDateExclusive==originalEnd);
                    await Menu("Üyelik detayları","freeze-history");
                    await MenuState(["Dondur"],["Dondurmayı kaldır"]);
                    await Menu("Dondur","freeze-future",d=>{
                        var dates=d.Controls.OfType<DateTimePicker>().ToArray();
                        dates[0].Value=dates[0].Value.AddDays(2);
                        d.Controls.OfType<TextBox>().Single().Text="Gelecek plan";
                    });
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Status=="Active");
                    await MenuState(["Dondurmayı kaldır"],["Dondur"]);
                    await Menu("Dondurmayı kaldır","yes");
                                        await Click("Giriş / Çıkış");Snap("visits");var combo=All(f).OfType<ComboBox>().Single();
                    combo.SelectedIndex=combo.Items.Cast<string>().ToList().FindIndex(x=>x.Contains("Üye 15"));
                    await Click("Giriş yap");SelectRow<VisitDto>(x=>x.MemberName.EndsWith("15")&&x.CheckOutAt==null);
                    await Click("Çıkış yap");SelectRow<VisitDto>(x=>x.MemberName.EndsWith("15")&&x.CheckOutAt!=null);
                    await Click("AI Asistan");
                    if(!skipAi) {
                        await Click("Analiz oluştur");Require(All(f).OfType<RichTextBox>().Single().Text.Contains("BULGULAR"));
                        aiVerified=true;Snap("ai");
                    }
                    await Click("PDF raporu","pdf");Require(File.ReadAllBytes(Path.Combine(dir,"example.pdf")).Take(4).SequenceEqual("%PDF"u8.ToArray()));
                    await Click("Genel Bakış");await Click("Üyeliği yenile","dashboard-renewal");
                    Require(Grid().Rows.Count==17);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15"));
                    await Click("Üyeliği yenile","renewal");Require(Grid().Rows.Count==18);
                    await Click("Yeni üyelik","new-sale",dialog=>{
                        var person=dialog.Controls.OfType<ComboBox>().First();
                        person.SelectedIndex=person.Items.Cast<string>().ToList().FindIndex(x=>x.Contains("Üye 10"));
                    });
                    Require(Grid().Rows.Count==19);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("10")&&x.Status=="Active");
                    await PaymentHistory();
                    await Click("Üyeler");
                    SelectRow<MemberDto>(x=>x.FullName.EndsWith("01"));
                    await MemberSale("renewal-for-conflict");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("01")&&x.Status=="Active");
                    await Menu("Dondur","freeze-overlap",d=>d.Controls.OfType<TextBox>().Single().Text="Çakışma", "notice:başka bir üyelik");
                    await Click("Giriş / Çıkış");
                    await Click("Giriş yap"); // No selection produces an inline explanation.
                    Require(All(f).OfType<Label>().Any(x=>x.Text.Contains("listeden üye seçin")));
                    foreach(string route in new[]{"Genel Bakış","Üyeler","Paketler","Üyelikler","Ödemeler","Giriş / Çıkış","AI Asistan"}){
                        await Click(route);Require(!All(f).OfType<Button>().Any(x=>x.Text=="Yenile"));
                    }
                    pass=true;
                }catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message+" "+e.StackTrace?.Split('\n').Last());}
                finally{timer.Stop();f.Close();}
            };
            System.Windows.Forms.Application.Run(f);
            File.WriteAllText(Path.Combine(dir,"verified-actions.json"),System.Text.Json.JsonSerializer.Serialize(
                new { Mode=demoMode?"Demo":"Standard", Passed=pass, SyntheticSchema=true, AiVerified=aiVerified, AiSkipped=skipAi, AiOnly=aiOnly, DetailsOnly=detailsOnly, AppearanceOnly=appearanceOnly, SpinnerVerified=spinnerVerified, Actions=verifiedActions },
                new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            return pass?0:1;
        }
        finally{
            db.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if(appearanceOnly){
                if(oldPreference is null){if(File.Exists(preference))File.Delete(preference);}
                else File.WriteAllBytes(preference,oldPreference);
            }
        }
    }
}
