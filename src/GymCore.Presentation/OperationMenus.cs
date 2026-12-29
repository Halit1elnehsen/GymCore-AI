namespace GymCore.Presentation;

public sealed partial class MainForm
{
    sealed class MenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => AppTheme.Surface;
        public override Color MenuItemSelected => Lilac;
        public override Color ImageMarginGradientBegin => AppTheme.Surface;
        public override Color ImageMarginGradientEnd => AppTheme.Surface;
        public override Color MenuItemBorder => Lilac;
        public override Color MenuBorder => AppTheme.Rule;
    }

    void Operations<T>(DataGridView grid, Action<ContextMenuStrip, T> populate) where T : class
    {
        var menu = new ContextMenuStrip
        {
            Font = Font,
            ShowImageMargin = false,
            ShowCheckMargin = false,
            Renderer = new ToolStripProfessionalRenderer(new MenuColors()),
            AccessibleName = "Seçili kayıt işlemleri"
        };
        Button? button = null;
        button = ActionButton("İşlemler ▾", _ =>
        {
            if (grid.CurrentRow?.Tag is not T row) { Explain("Önce tablodan bir kayıt seçin."); return Task.CompletedTask; }
            while (menu.Items.Count > 0) menu.Items[0].Dispose();
            populate(menu, row);
            menu.BackColor = AppTheme.Surface;
            menu.ForeColor = Ink;
            status.Text = row is GymCore.Application.Members.MemberDto { IsActive: false }
                ? "Seçilen üye zaten pasif. Aktifleştir seçeneğini kullanabilirsiniz."
                : "Seçilen kayıt için uygun işlemi seçin.";
            menu.Show(button!, new Point(0, button!.Height));
            return Task.CompletedTask;
        });
        button.AccessibleName = "İşlemler";
        button.ContextMenuStrip = menu;
        button.Disposed += (_, _) => menu.Dispose();
        tools.Controls.Add(button);
    }

    void MenuAction(ContextMenuStrip menu, string text, Func<IServiceProvider, Task> operation)
    {
        var item = new ToolStripMenuItem(text) { ForeColor = Ink, Padding = new Padding(6, 6, 10, 6) };
        item.Click += async (_, _) => { menu.Close(); await Run(operation); };
        menu.Items.Add(item);
    }
}
