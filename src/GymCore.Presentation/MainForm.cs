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
    static readonly Color Purple = Color.FromArgb(92, 72, 219), Ink = Color.FromArgb(33, 34, 65),
        Muted = Color.FromArgb(99, 105, 134), Canvas = Color.FromArgb(245, 246, 252), Lilac = Color.FromArgb(234, 230, 255);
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
        badge.ForeColor = Purple;
        badge.Margin = new Padding(9, 5, 0, 28);
        side.Controls.Add(badge);
        string[] glyphs = ["\uE80F", "\uE716", "\uE7B8", "\uE8D7", "\uE8C7", "\uE751", "\uE945"];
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
            nav.Tag = glyphs[i];
            links.Add(nav);
            side.Controls.Add(nav);
        }
        var area = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 22, 24, 12) };
        var top = new Panel { Dock = DockStyle.Top, Height = 64 };
        var export = ActionButton("PDF raporu", Export, true);
        export.Dock = DockStyle.Right;
        top.Controls.AddRange([title, export]);
        status.Dock = DockStyle.Bottom;
        status.AutoSize = false;
        status.Height = 32;
        status.TextAlign = ContentAlignment.MiddleLeft;
        area.Controls.AddRange([body, tools, top, status]);
        Controls.AddRange([area, side]);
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
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(75, 53, 195) : Lilac;
        b.Click += async (_, _) => await Run(action);
        return b;
    }

    async Task Run(Func<IServiceProvider, Task> action)
    {
        if (busy) return;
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
    Task LoadPage(int target)
    {
        if (target != page) query = "";
        page = target;
        return RefreshPage();
    }
    async Task RefreshPage()
    {
        await using var scope = factory.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        Clear(body);
        Clear(tools);
        title.Text = pages[page];
        for (int i = 0; i < links.Count; i++)
        {
            var b = links[i];
            b.BackColor = i == page ? Purple : Color.White;
            b.ForeColor = i == page ? Color.White : Ink;
            b.FlatAppearance.MouseOverBackColor = i == page ? Purple : Lilac;
            b.Image?.Dispose();
            var icon = new Bitmap(32, 24);
            using var g = Graphics.FromImage(icon);
            using var font = new Font("Segoe MDL2 Assets", 13);
            TextRenderer.DrawText(g, (string)b.Tag!, font, new Point(0, 2), b.ForeColor, TextFormatFlags.NoPadding);
            b.Image = icon;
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
        tools.Controls.Add(ActionButton("Yenile", _ => RefreshPage()));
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
            else status.Text = "Önce tablodan bir kayıt seçin.";
        }, primary));
    }
    async Task Dashboard(IServiceProvider sp)
    {
        var data = await sp.GetRequiredService<DashboardService>().GetAsync(Ct);
        var cards = new TableLayoutPanel { Dock = DockStyle.Top, Height = 108, ColumnCount = 4, RowCount = 1 };
        void Card(string label, string value)
        {
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var box = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                FlowDirection = FlowDirection.TopDown,
                Margin = new Padding(0, 0, 10, 12),
                Padding = new Padding(11, 7, 0, 0)
            };
            var n = Caption(value, 18, true); n.ForeColor = Purple;
            box.Controls.AddRange([Caption(label, 10), n]);
            cards.Controls.Add(box);
        }
        Card("Aktif üye", data.ActiveMemberCount.ToString());
        Card("Yakında bitecek", data.ExpiringCount.ToString());
        Card("Aylık tahsilat", data.MonthlyCollections.ToString("N0") + " ₺");
        Card("Bugünkü giriş", data.TodayVisits.ToString());
        var grid = Table(data.ExpiringMemberships, ("Üye", x => x.MemberName), ("Paket", x => x.PlanName), ("Son gün", x => x.LastValidDay), ("Kalan", x => x.Balance.ToString("C")));
        var label = Caption("Yaklaşan yenilemeler", 12, true); label.Dock = DockStyle.Top; label.Padding = new Padding(0, 10, 0, 10);
        var chart = new Panel { Dock = DockStyle.Top, Height = 148, BackColor = Color.White };
        bool income = false;
        chart.Paint += (_, e) =>
        {
            var points = income ? data.MonthlySeries.Select(x => (x.MonthStart.ToString("MMM"), x.Amount)).ToArray() :
                data.WeeklyVisits.Select(x => (x.Date.ToString("ddd"), (decimal)x.Count)).ToArray();
            if (points.Length == 0) return;
            var max = Math.Max(1, points.Max(x => x.Item2));
            var w = chart.Width / points.Length;
            using var brush = new SolidBrush(Purple);
            for (int i = 0; i < points.Length; i++)
            {
                int h = (int)((chart.Height - 64) * points[i].Item2 / max), x = w * i + w / 2;
                e.Graphics.FillRectangle(brush, x - w / 5, chart.Height - 32 - h, w * 2 / 5, h);
                TextRenderer.DrawText(e.Graphics, points[i].Item1, Font, new Rectangle(i * w, chart.Height - 30, w, 26), Muted, TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(e.Graphics, points[i].Item2.ToString("N0"), Font, new Rectangle(i * w, chart.Height - 57 - h, w, 24), Ink, TextFormatFlags.HorizontalCenter);
            }
        };
        chart.Resize += (_, _) => chart.Invalidate();
        body.Controls.AddRange([grid, label, chart, cards]);
        tools.Controls.Add(ActionButton("Haftalık giriş", _ => { income = false; chart.Invalidate(); return Task.CompletedTask; }));
        tools.Controls.Add(ActionButton("Aylık gelir", _ => { income = true; chart.Invalidate(); return Task.CompletedTask; }));
        Command<MembershipDto>(grid, "Üyeliği yenile", (s, r) => Sell(s, r.MemberId), true);
        tools.Controls.Add(ActionButton("Hızlı giriş", _ => LoadPage(5)));
        status.Text = $"Son 30 gün  •  Yoğun saat {data.PeakVisitWindow.StartHour:00}:00   •   {data.PeakVisitWindow.VisitCount} giriş";
    }
}
