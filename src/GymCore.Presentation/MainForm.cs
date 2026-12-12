using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using GymCore.Presentation.Modules.Attendance;
using GymCore.Presentation.Modules.Members;
using GymCore.Presentation.Modules.Memberships;
using GymCore.Presentation.Modules.Payments;
using GymCore.Presentation.Modules.Plans;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation;

public sealed class MainForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;

    public MainForm(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        Text = "GymCore AI";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 500);
        Size = new Size(1100, 700);

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(new XtraTabPage { Text = "Üyeler", Controls = { new MemberView(_scopeFactory) } });
        tabs.TabPages.Add(new XtraTabPage { Text = "Üyelik Paketleri", Controls = { new PlanView(_scopeFactory) } });
        tabs.TabPages.Add(new XtraTabPage { Text = "Üyelikler", Controls = { new MembershipView(_scopeFactory) } });
        tabs.TabPages.Add(new XtraTabPage { Text = "Ödemeler", Controls = { new PaymentView(_scopeFactory) } });
        tabs.TabPages.Add(new XtraTabPage { Text = "Giriş/Çıkış", Controls = { new AttendanceView(_scopeFactory) } });
        Controls.Add(tabs);
    }
}
