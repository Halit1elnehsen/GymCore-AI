using DevExpress.XtraEditors;
using DevExpress.XtraGrid;

namespace GymCore.Presentation;

public sealed class MainForm : XtraForm
{
    public MainForm()
    {
        Text = "GymCore AI";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 500);
        Size = new Size(1100, 700);

        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);
    }
}
