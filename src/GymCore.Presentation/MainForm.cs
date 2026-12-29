using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Attendance;
using GymCore.Application.Dashboard;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Application.Reports;
using GymCore.Domain.Payments;
using GymCore.Presentation.Common;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation;

public sealed partial class MainForm : Form
{
    static Color Purple => AppTheme.Primary;
    static Color Ink => AppTheme.Ink;
    static Color Muted => AppTheme.Muted;
    static Color Canvas => AppTheme.Canvas;
    static Color Lilac => AppTheme.Lilac;
    readonly Button themeButton;
    readonly IServiceScopeFactory factory;
    readonly bool demo;
    readonly Panel body = new() { Dock = DockStyle.Fill };
    readonly FlowLayoutPanel tools = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 4, 0, 10) };
    readonly Label title = Caption("", 20, true), status = Caption("", 10);
    readonly string[] pages = ["Genel Bakış", "Üyeler", "Paketler", "Üyelikler", "Ödemeler", "Giriş / Çıkış", "AI Asistan"];
    readonly List<Button> links = [];
    readonly CancellationTokenSource lifetime = new();
    CancellationToken Ct => lifetime.Token;
    int page;
    bool busy;
    string query = "";
    static Label Caption(string text, float size, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = bold ? Ink : Muted,
        Margin = new Padding(4, 6, 4, 4)
    };
    public MainForm(IServiceScopeFactory factory, bool demo)
    {
        this.factory = factory;
        this.demo = demo;
        ApplicationBranding.Apply(this);
        Text = "GymCore AI  •  " + (demo ? "SENTETİK DEMO" : "Salon yönetimi");
        Font = new Font("Segoe UI", 10);
        ForeColor = Ink;
        BackColor = Canvas;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(880, 530);
        Size = new Size(1380, 820);
        StartPosition = FormStartPosition.CenterScreen;
        var side = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 212,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(13, 22, 0, 0)
        };
        var brand = Caption("GymCore AI", 13, true);
        using var logo = Icon!.ToBitmap();
        brand.Image = new Bitmap(logo, new Size(32, 32));
        brand.ImageAlign = ContentAlignment.MiddleLeft;
        brand.AutoSize = false;
        brand.TextAlign = ContentAlignment.MiddleRight;
        brand.Size = new Size(179, 42);
        side.Controls.Add(brand);
        var badge = Caption(demo ? "SENTETİK DEMO" : "SALON YÖNETİMİ", 9, true);
        badge.AutoSize = false;
        badge.Size = new Size(178, 22);
        badge.ForeColor = AppTheme.Accent;
        badge.Tag = "accent";
        badge.Margin = new Padding(9, 5, 0, 28);
        side.Controls.Add(badge);
        for (int i = 0; i < pages.Length; i++)
        {
            if (i == 1 || i == 6) side.Controls.Add(Caption(i == 1 ? "  YÖNETİM" : "  ANALİZ", 9));
            int index = i;
            var nav = ActionButton(pages[i], _ => LoadPage(index));
            nav.Size = new Size(178, 44);
            nav.AutoSize = false;
            nav.TextAlign = ContentAlignment.MiddleLeft;
            nav.Padding = new Padding(14, 0, 0, 0);
            nav.ImageAlign = ContentAlignment.MiddleLeft;
            nav.TextImageRelation = TextImageRelation.ImageBeforeText;

            links.Add(nav);
            side.Controls.Add(nav);
        }
        themeButton = ActionButton("Gece modu", _ =>
        {
            bool saved = AppTheme.Toggle();
            ApplyAppearance();
            status.Text = saved ? "Görünüm tercihi kaydedildi." : "Görünüm değişti ancak tercih bu bilgisayarda kaydedilemedi.";
            return Task.CompletedTask;
        });
        themeButton.Size = new Size(178, 42);
        themeButton.AutoSize = false;
        themeButton.Margin = new Padding(2, 24, 0, 4);
        side.Controls.Add(themeButton);
        var area = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 6) };
        var top = new Panel { Dock = DockStyle.Top, Height = 52 };
        var export = ActionButton("PDF raporu", Export, true);
        export.Dock = DockStyle.Right;
        top.Controls.AddRange([title, export]);
        status.Dock = DockStyle.Bottom;
        status.AutoSize = false;
        status.Height = 26;
        status.TextAlign = ContentAlignment.MiddleLeft;
        area.Controls.AddRange([body, tools, top, status]);
        Controls.AddRange([area, side]);
        ApplyAppearance();
        Shown += async (_, _) => await Run(_ => LoadPage(0));
        FormClosed += (_, _) => lifetime.Cancel();
    }

    Button ActionButton(string text, Func<IServiceProvider, Task> action, bool primary = false)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(88, 38),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Purple : Color.White,
            ForeColor = primary ? Color.White : Ink,
            Padding = new Padding(10, 3, 10, 3),
            Margin = new Padding(2, 3, 6, 3),
            Tag = primary ? "primary" : null,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(75, 53, 195) : Lilac;
        b.Click += async (_, _) => await Run(action);
        return b;
    }

    async Task Run(Func<IServiceProvider, Task> action)
    {
        if (busy) { status.Text = "Önceki işlem tamamlanıyor. Lütfen bekleyin."; return; }
        busy = true;
        UseWaitCursor = false;
        status.Text = "İşlem sürüyor…";
        try
        {
            await using var scope = factory.CreateAsyncScope();
            await action(scope.ServiceProvider);
            if (status.Text == "İşlem sürüyor…") status.Text = "Hazır";
        }
        catch (Exception ex) when (!IsDisposed)
        {
            status.Text = "İşlem tamamlanamadı.";
            UiErrorPresenter.Show(this, ex);
        }
        catch (Exception) when (IsDisposed) { }
        finally { busy = false; if (!IsDisposed) UseWaitCursor = false; }
    }

    static void Clear(Control host)
    {
        while (host.Controls.Count > 0) host.Controls[0].Dispose();
    }
    async Task LoadPage(int target)
    {
        if (target != page) query = "";
        page = target;
        await RefreshPage();
        if (!IsDisposed) PageReveal.ShowOn(body);
    }
    async Task RefreshPage()
    {
        await using var scope = factory.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var selected = body.Controls.OfType<DataGridView>().FirstOrDefault()?.CurrentRow?.Tag;
        Clear(body);
        Clear(tools);
        title.Text = pages[page];
        for (int i = 0; i < links.Count; i++)
        {
            var b = links[i];
            b.BackColor = i == page ? Purple : Color.White;
            b.ForeColor = i == page ? Color.White : Ink;
            b.FlatAppearance.MouseOverBackColor = i == page ? Purple : Lilac;

        }
        status.Text = demo ? "Demo • Sentetik kayıtlar" : "Salon yönetimi";
        switch (page)
        {
            case 0: await Dashboard(sp); break;
            case 1: await Members(sp); break;
            case 2: await Plans(sp); break;
            case 3: case 4: await Subscriptions(sp); break;
            case 5: await Visits(sp); break;
            case 6: Analysis(sp); break;
        }
        if (selected is not null)
        {
            static long? Key(object? value) => value switch
            {
                GymCore.Application.Members.MemberDto x => x.Id,
                GymCore.Application.Memberships.PlanDto x => x.Id,
                GymCore.Application.Memberships.MembershipDto x => x.Id,
                GymCore.Application.Attendance.VisitDto x => x.Id,
                _ => null
            };
            var grid = body.Controls.OfType<DataGridView>().FirstOrDefault();
            var row = grid?.Rows.Cast<DataGridViewRow>().FirstOrDefault(r =>
                r.Tag?.GetType() == selected.GetType() && Key(r.Tag) == Key(selected));
            if (row is not null) grid!.CurrentCell = row.Cells[0];
        }
        ApplyAppearance();
    }
    async Task Export(IServiceProvider sp)
    {
        var end = sp.GetRequiredService<IClock>().Today;
        using var file = new SaveFileDialog
        {
            Filter = "PDF (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = $"GymCore-{(demo ? "Demo-" : "")}{DateTime.Now:yyyyMMdd-HHmmss}.pdf",
            Title = "Son 30 günlük raporu kaydet"
        };
        UseWaitCursor = false;
        if (file.ShowDialog(this) != DialogResult.OK) return;
        var bytes = await sp.GetRequiredService<GymReportService>().GenerateSummaryPdfAsync(end.AddDays(-29), end, Ct);
        await File.WriteAllBytesAsync(file.FileName, bytes, Ct);
        status.Text = "PDF kaydedildi • " + Path.GetFileName(file.FileName);
    }

    static DataGridView Table<T>(IEnumerable<T> rows, params (string Header, Func<T, object?> Value)[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Canvas,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 44
        };
        grid.ColumnHeadersDefaultCellStyle = new() { BackColor = Lilac, ForeColor = Ink, SelectionBackColor = Lilac, SelectionForeColor = Ink, Padding = new Padding(7, 0, 0, 0) };
        grid.DefaultCellStyle = new() { ForeColor = Ink, SelectionBackColor = Color.FromArgb(222, 217, 255), SelectionForeColor = Ink, Padding = new Padding(7, 0, 0, 0) };
        grid.RowTemplate.Height = 42;
        foreach (var c in columns) grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = c.Header, MinimumWidth = 98, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var r in rows) grid.Rows[grid.Rows.Add(columns.Select(c => c.Value(r) ?? "—").ToArray())].Tag = r;
        return grid;
    }

    void Command<T>(DataGridView grid, string text, Func<IServiceProvider, T, Task> execute, bool primary = false)
    {
        tools.Controls.Add(ActionButton(text, async sp =>
        {
            if (grid.CurrentRow?.Tag is T row) await execute(sp, row);
            else Explain("Önce tablodan bir kayıt seçin.");
        }, primary));
    }
}
