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
        if(args.Length is <1 or >2 || args.Length==2 && args[1]!="--standard")
            throw new ArgumentException("Expected evidence folder and optional --standard.");
        var demoMode=args.Length==1;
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
            f.Shown+=async (_,_)=>{
                var busy=typeof(MainForm).GetField("busy",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
                async Task Wait(){
                    for(int i=0;i<600 && (bool)busy.GetValue(f)!;i++)await Task.Delay(100);
                    if((bool)busy.GetValue(f)!)throw new Exception("Timeout");
                    await Task.Delay(120);
                }
                string? expected=null,unexpected=null;
                Action<Form>? configure=null;
                void Snap(string name,Form? form=null){
                    form??=f;
                    using var pic=new Bitmap(form.Width,form.Height);
                    form.DrawToBitmap(pic,form.ClientRectangle with {Width=form.Width,Height=form.Height});
                    pic.Save(Path.Combine(dir,name+".png"));
                }
                using var timer=new System.Windows.Forms.Timer{Interval=200};
                timer.Tick+=(_,_)=>{
                    var form=System.Windows.Forms.Application.OpenForms.Cast<Form>().LastOrDefault();
                    if(form!=null && form!=f && form.Visible){
                        var mode=expected;expected=null;
                        if(mode==null){unexpected="Unexpected dialog";form.Close();return;}
                        if(mode=="history"){Snap(mode,form);form.Close();return;}
                        configure?.Invoke(form);
                        Snap(mode,form);
                        var b=form.Controls.OfType<Button>().First(x=>x.Text==(mode=="cancel"?"Vazgeç":"Kaydet"));
                        b.PerformClick();
                        return;
                    }
                    var h=GetActiveWindow();
                    if(h==0||h==f.Handle||Control.FromHandle(h)!=null)return;
                    if(expected=="yes" && GetDlgItem(h,6)!=0){expected=null;SendMessage(GetDlgItem(h,6),245,0,0);return;}
                    if(expected=="pdf" && GetDlgItem(h,1)!=0){
                        IntPtr input=0;
                        EnumChildWindows(h,(child,_)=>{var name=new System.Text.StringBuilder(128);GetClassName(child,name,128);if(GetDlgCtrlID(child)==1001 && name.ToString()=="Edit")input=child;return true;},0);
                        if(input==0)return;
                        if(SendMessage(input,12,0,Path.Combine(dir,"example.pdf"))==0)return;
                        expected=null;PostMessage(GetDlgItem(h,1),245,0,0);return;
                    }
                    if(GetDlgItem(h,1)!=0){unexpected="Application warning";SendMessage(GetDlgItem(h,1),245,0,0);}
                };

                async Task Click(string button,string? mode=null,Action<Form>? setup=null){
                    Console.WriteLine(button+" "+mode);
                    expected=mode;configure=setup;
                    All(f).OfType<Button>().Single(b=>b.Text==button).PerformClick();
                    await Wait();
                    if(expected!=null||unexpected!=null)throw new Exception(unexpected??"Dialog missing: "+expected);
                }
                DataGridView Grid()=>All(f).OfType<DataGridView>().Single();
                void SelectRow<T>(Func<T,bool> match)=>Grid().CurrentCell=Grid().Rows.Cast<DataGridViewRow>().First(r=>r.Tag is T t&&match(t)).Cells[0];
                void Require(bool ok){if(!ok)throw new Exception("State assertion failed");}
                try{
                    await Wait();
                    // Both windows receive the same synthetic provider. Only the mode label may differ.
                    using(var peer=new MainForm(db.Provider.GetRequiredService<IServiceScopeFactory>(),!demoMode))
                    {
                        peer.Size=f.Size;
                        peer.Show();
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
                            var first=Snapshot(f);var second=Snapshot(peer);
                            if(!first.SequenceEqual(second)){
                                var differences=first.Zip(second).Where(pair=>pair.First!=pair.Second).Take(5);
                                foreach(var difference in differences) Console.WriteLine(difference);
                                throw new Exception("Mode parity failed on "+routes[index]);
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
                    await Click("Yenile");
                    All(f).OfType<TextBox>().Single().Text="Üye 15";
                    await Click("Ara");Require(Grid().Rows.Count==1);
                    All(f).OfType<TextBox>().Single().Clear();
                    await Click("Ara");Require(Grid().Rows.Count==15);
                    await Click("Yeni üye","member-new",d=>d.Controls.OfType<TextBox>().First().Text="Sentetik Deneme");
                    Require(Grid().Rows.Count==16);
                    SelectRow<MemberDto>(x=>x.FullName=="Sentetik Deneme");
                    await Click("Düzenle","member-edit",d=>d.Controls.OfType<TextBox>().First().Text="Sentetik Güncel");
                    SelectRow<MemberDto>(x=>x.FullName=="Sentetik Güncel");
                    await Click("Pasife al","yes");SelectRow<MemberDto>(x=>x.FullName=="Sentetik Güncel"&&!x.IsActive);
                    await Click("Sil","yes");Require(Grid().Rows.Count==15);
                    await Click("Paketler");Snap("plans");
                    await Click("Yeni paket","plan-new",d=>{d.Controls.OfType<TextBox>().First().Text="Örnek paket";d.Controls.OfType<NumericUpDown>().Last().Value=750;});
                    SelectRow<PlanDto>(x=>x.Name=="Örnek paket");await Click("Düzenle","plan-edit",d=>d.Controls.OfType<NumericUpDown>().Last().Value=800);
                    SelectRow<PlanDto>(x=>x.Price==800);await Click("Pasife al","yes");SelectRow<PlanDto>(x=>x.Price==800&&!x.IsActive);
                    await Click("Sil","yes");Require(Grid().Rows.Count==3);
                    await Click("Üyelikler");Snap("subscriptions");
                    await Click("Yeni satış","cancel");await Click("Üyeliği yenile","cancel");
                    SelectRow<MembershipDto>(x=>x.Status=="Upcoming");await Click("İptal et","yes");
                    SelectRow<MembershipDto>(x=>x.Status=="Cancelled");
                    await Click("Üyeler");SelectRow<MemberDto>(x=>x.FullName.EndsWith("15"));
                    await Click("Üyelik başlat","sale");SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15"));
                    await Click("Ödeme al","payment",d=>d.Controls.OfType<NumericUpDown>().Single().Value=350);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.AgreedPrice-x.Balance==350);
                    await Click("Ödemeler");Snap("payments");SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15"));
                    await Click("Ödeme geçmişi","history");await Click("Ödeme al","full-payment");
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15")&&x.Balance==0);
                    await Click("Giriş / Çıkış");Snap("visits");var combo=All(f).OfType<ComboBox>().Single();
                    combo.SelectedIndex=combo.Items.Cast<string>().ToList().FindIndex(x=>x.Contains("Üye 15"));
                    await Click("Giriş yap");SelectRow<VisitDto>(x=>x.MemberName.EndsWith("15")&&x.CheckOutAt==null);
                    await Click("Çıkış yap");SelectRow<VisitDto>(x=>x.MemberName.EndsWith("15")&&x.CheckOutAt!=null);
                    await Click("AI Asistan");await Click("Analiz oluştur");Require(All(f).OfType<RichTextBox>().Single().Text.Contains("BULGULAR"));Snap("ai");
                    await Click("PDF raporu","pdf");Require(File.ReadAllBytes(Path.Combine(dir,"example.pdf")).Take(4).SequenceEqual("%PDF"u8.ToArray()));
                    await Click("Genel Bakış");await Click("Üyeliği yenile","dashboard-renewal");
                    Require(Grid().Rows.Count==17);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("15"));
                    await Click("Üyeliği yenile","renewal");Require(Grid().Rows.Count==18);
                    await Click("Yeni satış","new-sale",dialog=>{
                        var person=dialog.Controls.OfType<ComboBox>().First();
                        person.SelectedIndex=person.Items.Cast<string>().ToList().FindIndex(x=>x.Contains("Üye 10"));
                    });
                    Require(Grid().Rows.Count==19);
                    SelectRow<MembershipDto>(x=>x.MemberName.EndsWith("10")&&x.Status=="Active");
                    await Click("Ödeme geçmişi","history");
                    pass=true;
                }catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message+" "+e.StackTrace?.Split('\n').Last());}
                finally{timer.Stop();f.Close();}
            };
            System.Windows.Forms.Application.Run(f);
            return pass?0:1;
        }
        finally{db.DisposeAsync().AsTask().GetAwaiter().GetResult();}
    }
}
