using System.IO.Compression;
using System.Reflection;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        bool quiet=args is ["--quiet"];
        if(!quiet && args.Length>0)return 2;
        var parent=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs");
        var root=Path.Combine(parent,"GymCore Standard");
        var exe=Path.Combine(root,"GymCore.Presentation.exe");
        var desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var staging=Path.Combine(parent,"GymCore-"+Guid.NewGuid().ToString("N"));
        var links=new[]{("GymCore AI Standard",""),("GymCore AI Demo","--demo")};
        const string title="GymCore AI • Standard";
        if(!quiet && MessageBox.Show("GymCore AI bu kullanıcı için kurulsun mu?\n\n%LOCALAPPDATA%\\Programs\\GymCore Standard\n\nNormal ve Demo kısayolları masaüstüne eklenecek. PostgreSQL ve bağlantı ayarları ayrıca gereklidir. Mevcut veriler değişmez.",title,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 2;
        var created=new List<string>();
        var installed=false;
        try
        {
            if(Directory.Exists(root)||links.Any(x=>File.Exists(Path.Combine(desktop,x.Item1+".lnk"))))
                throw new IOException("Existing installation.");
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("GymCore.zip")!;
            ZipFile.ExtractToDirectory(stream,staging);
            if(!File.Exists(Path.Combine(staging,Path.GetFileName(exe))))throw new InvalidDataException();
            Directory.Move(staging,root);
            installed=true;
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true)!)!;
            foreach(var (name,arguments) in links)
            {
                var path=Path.Combine(desktop,name+".lnk");
                dynamic shortcut=shell.CreateShortcut(path);
                shortcut.TargetPath=exe;
                shortcut.Arguments=arguments;
                shortcut.WorkingDirectory=root;
                shortcut.IconLocation=exe+",0";
                shortcut.Description=name;
                shortcut.Save();
                created.Add(path);
                dynamic saved=shell.CreateShortcut(path);
                if(saved.TargetPath!=exe||saved.Arguments!=arguments)throw new IOException();
            }
            if(!quiet)MessageBox.Show("Kurulum tamamlandı. Masaüstünden GymCore AI Standard veya GymCore AI Demo simgesini açın.",title);
            return 0;
        }
        catch
        {
            foreach(var path in created) File.Delete(path);
            if(installed)Directory.Delete(root,true);
            if(!quiet)MessageBox.Show("Kurulum tamamlanamadı. Mevcut klasör ve kısayolların üzerine yazılmaz. Yazma izinlerini ve disk alanını kontrol edin.",title);
            return 1;
        }
        finally{if(Directory.Exists(staging))Directory.Delete(staging,true);}
    }
}
