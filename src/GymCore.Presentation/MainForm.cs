using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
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

        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);
    }
}
