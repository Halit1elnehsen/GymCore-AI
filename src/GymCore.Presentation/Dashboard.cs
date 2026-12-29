using GymCore.Application.Dashboard;
using GymCore.Application.Memberships;
using Microsoft.Extensions.DependencyInjection;
using System.Drawing.Drawing2D;

namespace GymCore.Presentation;

public sealed partial class MainForm
{
    sealed class Tile : Panel
    {
        public Tile(string name, Action<Graphics, int, int>? draw = null)
        {
            AccessibleName = name;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = AppTheme.Surface;
            if (draw == null) return;
            Paint += (_, e) =>
            {
                float factor = Math.Max(1f, DeviceDpi / 120f);
                e.Graphics.ScaleTransform(factor, factor);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                draw(e.Graphics, (int)(Width / factor), (int)(Height / factor));
            };
        }
    }

    static void Write(Graphics g, string value, int x, int y, int width, int height,
        float size, Color color, bool bold = false, bool center = false)
    {
        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Alignment = center ? StringAlignment.Center : StringAlignment.Near,
            FormatFlags = StringFormatFlags.NoWrap
        };
        using var brush = new SolidBrush(color);
        using var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        float measured = g.MeasureString(value, font).Width;
        using var fitted = new Font(font.FontFamily, size * Math.Min(1f, Math.Max(1, width) / Math.Max(1, measured)), font.Style, GraphicsUnit.Pixel);
        g.DrawString(value, fitted, brush, new RectangleF(x, y, width, height), format);
    }

    static string Money(decimal value) => value.ToString(value % 1 == 0 ? "N0" : "N2") + " ₺";
    static Tile Metric(string label, string value, Color accent, string glyph) =>
        new(label + " " + value, (g, w, h) =>
        {
            using var tint = new SolidBrush(Color.FromArgb(23, accent));
            g.FillEllipse(tint, w - 51, 12, 38, 38);
            using var symbol = new Font("Segoe MDL2 Assets", 18, GraphicsUnit.Pixel);
            using var pen = new SolidBrush(accent);
            g.DrawString(glyph, symbol, pen, w - 44, 21);
            Write(g, label, 14, 8, w - 67, 22, 14, Muted);
            Write(g, value, 13, 30, w - 32, 42, 27, Ink, true);
        });

    sealed class Series
    {
        public bool Line { get; set; }
        public required string Title { get; init; }
        public required string Period { get; init; }
        public required (string Label, decimal Value)[] Values { get; init; }
        public bool Currency { get; init; }
        public void Paint(Graphics g, int w, int h)
        {
            Write(g, Title, 13, 8, w - 26, 25, 16, Ink, true);
            Write(g, Period, 13, 33, w - 26, 20, 13, Muted);
            decimal max = Math.Max(1, Values.Max(v => v.Value));
            var baseline = h - 30;
            var step = (w - 20f) / Values.Length;
            var points = Values.Select((v, i) => new PointF(10 + (i + .5f) * step,
                baseline - (float)(v.Value / max) * (baseline - 82))).ToArray();
            using var rule = new Pen(AppTheme.Rule);
            for (int i = 0; i <= 3; i++)
            {
                var y = baseline - (baseline - 82) * i / 3;
                g.DrawLine(rule, 12, y, w - 12, y);
            }
            var color = Currency ? Color.FromArgb(13, 135, 134) : AppTheme.Accent;
            using var fill = new SolidBrush(color);
            using var stroke = new Pen(color, 2.6f);
            if (Line)
            {
                using var shade = new LinearGradientBrush(new Rectangle(0, 74, w, h - 74), Color.FromArgb(52, color), Color.Transparent, 90f);
                g.FillPolygon(shade, [.. points, new PointF(points[^1].X, baseline), new PointF(points[0].X, baseline)]);
                g.DrawLines(stroke, points);
            }
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                int x = (int)(10 + i * step), width = (int)step;
                if (Line)
                {
                    g.FillEllipse(Brushes.White, p.X - 4, p.Y - 4, 8, 8);
                    g.DrawEllipse(stroke, p.X - 4, p.Y - 4, 8, 8);
                }
                else
                {
                    float bar = Math.Min(30, step * .54f);
                    if (p.Y < baseline) g.FillRectangle(fill, p.X - bar / 2, p.Y, bar, baseline - p.Y);
                }
                var v = Values[i];
                var label = Currency && v.Value != 0 ? Money(v.Value) : v.Value.ToString("N0");
                Write(g, label, x, (int)p.Y - 25, width, 20, 13, Ink, true, true);
                Write(g, v.Label, x, baseline + 3, width, 22, 13, Muted, false, true);
            }
        }
    }

    static Tile Distribution(DashboardDto data, DateOnly today)
    {
        string[] order = ["Active", "Upcoming", "Frozen", "Expired", "Cancelled"];
        Color[] colors = [Purple, Color.Teal, Color.FromArgb(80, 140, 210), Color.FromArgb(231, 143, 40), Color.FromArgb(146, 147, 170)];
        var counts = order.Select(key => data.MembershipStatuses.FirstOrDefault(s => s.Status == key)?.Count ?? 0).ToArray();
        int total = counts.Sum();
        return new Tile("Üyelik durumları", (g, w, h) =>
        {
            Write(g, "Üyelik durumları", 13, 8, w - 26, 25, 16, Ink, true);
            Write(g, today.ToString("dd MMMM yyyy"), 13, 33, w - 26, 20, 13, Muted);
            int size = Math.Min(h - 90, Math.Min(140, (int)(w * .38))), x = 21, y = 56 + (h - 56 - size) / 2;
            float angle = -90;
            using var ring = new Pen(Canvas, 15);
            g.DrawEllipse(ring, x, y, size, size);
            for (int i = 0; i < order.Length; i++)
            {
                using var pen = new Pen(colors[i], 15);
                float sweep = 360f * counts[i] / Math.Max(total, 1);
                if (sweep > 0) g.DrawArc(pen, x, y, size, size, angle, sweep);
                angle += sweep;
                int row = 56 + (h - 56) / 2 - 62 + i * 25;
                g.FillEllipse(pen.Brush, x + size + 24, row + 8, 9, 9);
                Write(g, State(order[i]), x + size + 37, row, w - x - size - 81, 24, 13, Ink);
                Write(g, counts[i].ToString(), w - 40, row, 34, 24, 14, Ink, true, true);
            }
            Write(g, total.ToString(), x, y + size / 2 - 24, size, 28, 23, Ink, true, true);
            Write(g, "üyelik", x, y + size / 2 + 3, size, 20, 12, Muted, false, true);
        });
    }

    static Tile Peak(PeakVisitWindowDto peak, DateOnly today) =>
        new("Yoğun ziyaret saatleri", (g, w, h) =>
        {
            int offset = w < 650 ? 0 : 303;
            Write(g, "Yoğun ziyaret saatleri", 14, 5, 275, 23, 15, Ink, true);
            string peakText = peak.TotalVisits == 0 ? "Giriş bulunmuyor" :
                $"{peak.StartHour:00}:00 – {(peak.StartHour + 2) % 24:00}:00   •   {peak.VisitCount} giriş   (%{peak.PercentOfVisits})";
            Write(g, peakText, 14, 27, 275, 22, 14, AppTheme.Accent, true);
            Write(g, $"{today.AddDays(-29):dd MMM yyyy} – {today:dd MMM yyyy}", 14, 48, 275, 19, 12, Muted);
            var step = (w - offset - 24) / 24f;
            int max = Math.Max(1, peak.HourlyCounts.DefaultIfEmpty().Max());
            using var normal = new SolidBrush(Color.FromArgb(163, 148, 246));
            using var high = new SolidBrush(Purple);
            using var pale = new SolidBrush(Lilac);
            for (int i = 0; i < 24; i++)
            {
                var count = peak.HourlyCounts.ElementAtOrDefault(i);
                int height = (h > 150 ? 85 : 26) * count / max;
                int x = (int)(offset + 12 + i * step);
                g.FillRectangle(count == 0 ? pale : (i - peak.StartHour + 24) % 24 < 2 ? high : normal, x, h - 24 - height, step - 3, height + 3);
                if (count > 0) Write(g, count.ToString(), x, h - 42 - height, (int)step - 2, 18, 12, Ink, true, true);
                if (i % 3 == 0) Write(g, $"{i:00}", x - 2, h - 21, (int)step + 4, 18, 12, Muted, false, true);
            }
        });

    async Task Dashboard(IServiceProvider sp)
    {
        var data = await sp.GetRequiredService<DashboardService>().GetAsync(Ct);
        if (IsDisposed) return;
        var today = data.WeeklyVisits[^1].Date;
        var weekly = new Series
        {
            Title = "Haftalık giriş",
            Period = $"{today.AddDays(-6):dd MMM yyyy} – {today:dd MMM yyyy}",
            Values = data.WeeklyVisits.Select(v => (v.Date.ToString("ddd"), (decimal)v.Count)).ToArray()
        };
        var monthly = new Series
        {
            Title = "Aylık tahsilat • ₺",
            Period = $"{data.MonthlySeries[0].MonthStart:MMMM yyyy} – {today:MMMM yyyy}",
            Currency = true,
            Line = true,
            Values = data.MonthlySeries.Select(v => (v.MonthStart.ToString("MMM"), v.Amount)).ToArray()
        };
        var week = new Tile(weekly.Title, weekly.Paint);
        var month = new Tile(monthly.Title, monthly.Paint);
        var grid = Table(data.ExpiringMemberships, ("Üye", r => r.MemberName), ("Paket", r => r.PlanName),
            ("Son gün", r => r.LastValidDay), ("Kalan", r => Money(r.Balance)));
        var recent = Table(data.RecentMemberships, ("Üye", r => r.MemberName), ("Paket", r => r.PlanName),
            ("Başlangıç", r => r.StartDate), ("Durum", r => State(r.Status)));
        var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var surface = new Panel { Dock = DockStyle.Top };
        viewport.Controls.Add(surface);
        body.Controls.Add(viewport);
        Tile Records(string heading, DataGridView table)
        {
            var card = new Tile(heading);
            var headingLabel = Caption(heading, 11, true);
            headingLabel.Dock = DockStyle.Top;
            headingLabel.Padding = new Padding(12, 8, 0, 8);
            table.Font = new Font("Segoe UI", 9);
            table.ColumnHeadersHeight = 32;
            foreach (DataGridViewRow row in table.Rows) row.Height = 32;
            foreach (DataGridViewColumn col in table.Columns) col.MinimumWidth = 80;
            table.SizeChanged += (_, _) =>
            {
                int available = table.ClientSize.Height - table.ColumnHeadersHeight;
                if (available < 30 || table.Rows.Count == 0) return;
                int visible = Math.Max(1, available / 32);
                int rowHeight = Math.Clamp(available / visible, 30, 42);
                foreach (DataGridViewRow row in table.Rows)
                    if (row.Height != rowHeight) row.Height = rowHeight;
            };
            if (table.Rows.Count == 0)
            {
                card.Disposed += (_, _) => table.Dispose();
                var empty = Caption("Bu dönemde kayıt yok.", 10);
                empty.Dock = DockStyle.Top;
                empty.Padding = new Padding(12, 40, 0, 0);
                card.Controls.Add(empty);
            }
            else card.Controls.Add(table);
            card.Controls.Add(headingLabel);
            return card;
        }
        var tiles = new Tile[]{
            Metric("Aktif üye",data.ActiveMemberCount.ToString(),Purple,"\uE716"),
            Metric("Yakında bitecek",data.ExpiringCount.ToString(),Color.DarkOrange,"\uE787"),
            Metric("Aylık tahsilat",Money(data.MonthlyCollections),Color.Teal,"\uE8C7"),
            Metric("Bugünkü giriş",data.TodayVisits.ToString(),Purple,"\uE751"),
            week,month,Distribution(data,today),Peak(data.PeakVisitWindow,today),
            Records("Yaklaşan yenilemeler",grid),Records("Son üyelikler",recent)};
        surface.Controls.AddRange(tiles);
        void Arrange()
        {
            if (viewport.IsDisposed) return;
            int D(int px) => (int)Math.Round(px * Math.Max(1f, viewport.DeviceDpi / 120f));
            int available = Math.Min(viewport.ClientSize.Width, surface.ClientSize.Width);
            if (available <= 0) return;
            int columns = available >= D(970) ? 3 : available >= D(680) ? 2 : 1;
            int gap = D(12);
            int y = 0;
            surface.SuspendLayout();
            void Row(int index, int count, int height)
            {
                for (int i = 0; i < count; i++)
                {
                    int left = (available + gap) * i / count;
                    int right = (available + gap) * (i + 1) / count - gap;
                    tiles[index + i].SetBounds(left, y, Math.Max(1, right - left), height);
                }
                y += height + gap;
            }
            void LayoutRows()
            {
                y = 0;
                if (available >= D(780)) Row(0, 4, D(78));
                else { Row(0, 2, D(78)); Row(2, 2, D(78)); }
                int graphHeight = Math.Clamp(viewport.Height - D(402), D(204), D(280));
                if (columns == 3) { Row(4, 3, graphHeight); Row(7, 1, D(74)); }
                else
                {
                    if (columns == 2) { Row(4, 2, graphHeight); Row(6, 2, D(204)); }
                    else { Row(4, 1, graphHeight); Row(5, 1, graphHeight); Row(6, 1, D(204)); Row(7, 1, D(142)); }
                }

                if (available >= D(892)) Row(8, 2, Math.Max(D(174), viewport.Height - y - D(4)));
                else { Row(8, 1, D(204)); Row(9, 1, D(238)); }
            }
            LayoutRows();
            surface.Height = y - gap;
            surface.ResumeLayout();
        }
        bool queued = false;
        void Schedule(object? sender, EventArgs args)
        {
            if (queued || !viewport.IsHandleCreated || viewport.IsDisposed) return;
            queued = true;
            viewport.BeginInvoke(() => { queued = false; Arrange(); });
        }
        viewport.ClientSizeChanged += Schedule;
        surface.SizeChanged += Schedule;
        viewport.HandleCreated += Schedule;
        Arrange();
        void Switch(string text, Series series, Tile chart)
        {
            tools.Controls.Add(ActionButton(text, _ =>
            {
                series.Line = !series.Line;
                chart.Invalidate();
                viewport.ScrollControlIntoView(chart);
                status.Text = series.Title + "  •  " + (series.Line ? "Çizgi grafik" : "Sütun grafik");
                return Task.CompletedTask;
            }));
        }
        Switch("Haftalık giriş", weekly, week);
        Switch("Aylık gelir", monthly, month);
        Command<MembershipDto>(grid, "Üyeliği yenile", (s, r) => Sell(s, r.MemberId), true);
        tools.Controls.Add(ActionButton("Hızlı giriş", _ => LoadPage(5)));
        status.Text = "Grafik türünü değiştirmek için üstteki grafik düğmelerini kullanın.";
    }
}
