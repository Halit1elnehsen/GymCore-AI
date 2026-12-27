using LinearGradientBrush = System.Drawing.Drawing2D.LinearGradientBrush;
using GraphicsPath = System.Drawing.Drawing2D.GraphicsPath;
using SmoothingMode = System.Drawing.Drawing2D.SmoothingMode;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Attendance;
using GymCore.Application.Dashboard;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Dashboard;

public sealed class DashboardView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Action<bool> _showConnectionState;
    private readonly Action<string> _navigate;
    private readonly Action<PeakVisitWindowDto> _showPeakWindow;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Panel _viewport = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TableLayoutPanel _content = new() { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
    private readonly TableLayoutPanel _kpis = new() { Dock = DockStyle.Fill, BackColor = ThemeManager.Canvas };
    private readonly TableLayoutPanel _middle = new() { Dock = DockStyle.Fill, BackColor = ThemeManager.Canvas };
    private readonly TableLayoutPanel _lower = new() { Dock = DockStyle.Fill, BackColor = ThemeManager.Canvas };
    private readonly RowStyle _aiSummaryRow = new(SizeType.Absolute);
    private readonly RowStyle _aiStatusRow = new(SizeType.Absolute);
    private readonly RowStyle _chartHeaderRow = new(SizeType.Absolute);
    private readonly TableLayoutPanel _chartHeader = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly LabelControl[] _kpiValues = new LabelControl[4];
    private readonly ChartControl _chart = new() { Dock = DockStyle.Fill, BackColor = ThemeManager.Surface, AccessibleName = "Haftalık ziyaret ve gelir grafiği" };
    private readonly LabelControl _chartTotal = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
    private readonly SimpleButton _weeklyTab = new() { Text = "Salon yoğunluğu", Size = new Size(126, 34) };
    private readonly SimpleButton _revenueTab = new() { Text = "Gelir", Size = new Size(72, 34) };
    private readonly SimpleButton _lineTab = new() { Text = "Çizgi", Size = new Size(68, 34), AccessibleName = "Çizgi grafik" };
    private readonly SimpleButton _barTab = new() { Text = "Sütun", Size = new Size(72, 34), AccessibleName = "Sütun grafik" };
    private readonly LabelControl _aiSummary = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly LabelControl _aiStatus = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly SimpleButton _askAi = new() { Text = "Asistana sor", Size = new Size(150, 40), AccessibleName = "Gemini AI analizini çalıştır" };
    private readonly FlowLayoutPanel _renewalRows = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = ThemeManager.Surface, Padding = Padding.Empty };
    private readonly FlowLayoutPanel _recentRows = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = ThemeManager.Surface, Padding = Padding.Empty };
    private readonly LookUpEdit _quickMember = new();
    private readonly SimpleButton _quickCheckIn = new() { Text = "Giriş", Size = new Size(92, 42), AccessibleName = "Seçili üyeye giriş kaydı oluştur" };
    private readonly LabelControl _quickStatus = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
    private DashboardDto? _data;
    private readonly Func<long, Task> _openSale;
    private bool _loading;
    private bool _busy;
    private bool _showRevenue;
    private bool _showBars;
    private bool? _compact;
    private bool? _stackChartTabs;
    private bool _layingOut;

    public DashboardView(IServiceScopeFactory scopeFactory, Action<bool> showConnectionState,
        Action<string> navigate, Action<PeakVisitWindowDto> showPeakWindow, Func<long, Task> openSale)
    {
        _openSale = openSale;
        _scopeFactory = scopeFactory;
        _showConnectionState = showConnectionState;
        _navigate = navigate;
        _showPeakWindow = showPeakWindow;
        BuildLayout();
        _weeklyTab.Click += (_, _) => { _showRevenue = false; RenderChart(); };
        _revenueTab.Click += (_, _) => { _showRevenue = true; RenderChart(); };
        _lineTab.Click += (_, _) => { _showBars = false; RenderChart(); };
        _barTab.Click += (_, _) => { _showBars = true; RenderChart(); };
        _askAi.Click += async (_, _) => await RunAiAnalysisAsync();
        _quickMember.EditValueChanged += (_, _) => _quickCheckIn.Enabled = !_busy && !_loading && _quickMember.EditValue is long;
        _quickCheckIn.Click += async (_, _) => await CheckInAsync();
        _quickMember.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await CheckInAsync();
        };
        _renewalRows.ClientSizeChanged += (_, _) => ResizeRows(_renewalRows);
        _recentRows.ClientSizeChanged += (_, _) => ResizeRows(_recentRows);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        _viewport.BackColor = ThemeManager.Canvas;
        _content.BackColor = ThemeManager.Canvas;
        _content.Padding = new Padding(0, 2, 0, 0);
        for (var row = 0; row < 3; row++)
            _content.RowStyles.Add(new RowStyle(SizeType.Absolute));
        BuildKpis();
        _middle.Controls.AddRange([BuildChartCard(), BuildAiCard()]);
        _lower.Controls.AddRange([BuildRenewalCard(), BuildQuickEntryCard()]);
        _content.Controls.Add(_kpis, 0, 0);
        _content.Controls.Add(_middle, 0, 1);
        _content.Controls.Add(_lower, 0, 2);
        _viewport.Controls.Add(_content);
        Controls.Add(_viewport);
        _viewport.HandleCreated += (_, _) => UpdateDashboardLayout();
        _viewport.ClientSizeChanged += (_, _) => UpdateDashboardLayout();
        DpiChangedAfterParent += (_, _) => UpdateDashboardLayout();
        _aiSummary.TextChanged += (_, _) => UpdateDashboardLayout();
        _aiStatus.TextChanged += (_, _) => UpdateDashboardLayout();
        _quickCheckIn.Enabled = false;
        _quickStatus.Text = "Üye seçip giriş kaydı oluşturun.";
        _quickStatus.Appearance.ForeColor = ThemeManager.SecondaryText;
        _quickStatus.Appearance.Font = new Font("Segoe UI", 8F);
        _quickStatus.Appearance.Options.UseForeColor = true;
        _quickStatus.Appearance.Options.UseFont = true;
        EnableWrap(_quickStatus);
    }

    private void UpdateDashboardLayout()
    {
        if (_layingOut || !_viewport.IsHandleCreated || _viewport.ClientSize.Width < 1) return;

        _layingOut = true;
        try
        {
            // Reserve the scrollbar width so that scrolling itself cannot flip the column layout.
            var width = Math.Max(1, _viewport.Width - LogicalToDeviceUnits(20));
            var compact = width < LogicalToDeviceUnits(820);
            if (_compact != compact)
            {
                ArrangeCards(_kpis, compact ? [50, 50] : [25, 25, 25, 25]);
                ArrangeCards(_middle, compact ? [100] : [62, 38]);
                ArrangeCards(_lower, compact ? [100] : [62, 38]);
                _compact = compact;
            }

            var chartWidth = compact ? width : width * 62 / 100;
            var stackChartTabs = chartWidth < LogicalToDeviceUnits(435);
            if (_stackChartTabs != stackChartTabs)
            {
                ArrangeCards(_chartHeader, stackChartTabs ? [100] : [54, 46]);
                _stackChartTabs = stackChartTabs;
            }
            _chartHeaderRow.Height = LogicalToDeviceUnits(stackChartTabs ? 84 : 42);

            var aiWidth = Math.Max(1, (compact ? width : width * 38 / 100) - LogicalToDeviceUnits(68));
            _aiSummaryRow.Height = WrappedTextHeight(_aiSummary, aiWidth);
            _aiStatusRow.Height = WrappedTextHeight(_aiStatus, aiWidth);

            var verticalSpace = Math.Max(0, _viewport.ClientSize.Height - _content.Padding.Vertical);
            var kpiHeight = Math.Max(LogicalToDeviceUnits(compact ? 224 : 112), verticalSpace * 15 / 100);
            var chartHeight = LogicalToDeviceUnits(stackChartTabs ? 292 : 250);
            var aiHeight = LogicalToDeviceUnits(146) + (int)(_aiSummaryRow.Height + _aiStatusRow.Height);
            var middleMinimum = compact ? chartHeight + aiHeight : Math.Max(chartHeight, aiHeight);
            var middleHeight = Math.Max(middleMinimum, verticalSpace * 39 / 100);
            if (compact)
            {
                _middle.RowStyles[0].SizeType = SizeType.Absolute;
                _middle.RowStyles[0].Height = chartHeight;
            }
            var lowerHeight = Math.Max(LogicalToDeviceUnits(compact ? 500 : 260), verticalSpace - kpiHeight - middleHeight);
            _content.SuspendLayout();
            _content.RowStyles[0].Height = kpiHeight;
            _content.RowStyles[1].Height = middleHeight;
            _content.RowStyles[2].Height = lowerHeight;
            _content.Height = kpiHeight + middleHeight + lowerHeight + _content.Padding.Vertical;
            _content.ResumeLayout();
        }
        finally { _layingOut = false; }
        ResizeRows(_renewalRows);
        ResizeRows(_recentRows);
    }

    private int WrappedTextHeight(LabelControl label, int width)
    {
        using var graphics = _viewport.CreateGraphics();
        var measured = TextRenderer.MeasureText(graphics, label.Text, label.Appearance.Font,
            new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
        return measured.Height + LogicalToDeviceUnits(8);
    }

    private static void ArrangeCards(TableLayoutPanel layout, int[] columnWidths)
    {
        layout.SuspendLayout();
        var columns = columnWidths.Length;
        var rows = (layout.Controls.Count + columns - 1) / columns;
        layout.ColumnCount = columns;
        layout.RowCount = rows;
        layout.ColumnStyles.Clear();
        foreach (var width in columnWidths)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        layout.RowStyles.Clear();
        for (var row = 0; row < rows; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
        for (var index = 0; index < layout.Controls.Count; index++)
            layout.SetCellPosition(layout.Controls[index], new TableLayoutPanelCellPosition(index % columns, index / columns));
        layout.ResumeLayout();
    }

    private void BuildKpis()
    {
        var captions = new[] { "Aktif üye", "Bugünkü giriş", "Süresi dolacak", "Aylık gelir" };
        for (var column = 0; column < 4; column++)
        {
            var card = CreateCard(new Padding(18, 13, 16, 12));
            card.Margin = new Padding(5, 4, 7, 8);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = ThemeManager.Surface, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = ThemeManager.Surface, Padding = Padding.Empty };
            heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
            var iconColors = new[] { ColorTranslator.FromHtml("#EFECFF"), ColorTranslator.FromHtml("#E2F6EE"), ColorTranslator.FromHtml("#FFF2D9"), ColorTranslator.FromHtml("#E8F2FF") };
            var iconTextColors = new[] { ThemeManager.Accent, ThemeManager.Success, ColorTranslator.FromHtml("#97520C"), ColorTranslator.FromHtml("#2264B1") };
            var iconText = new[] { "A", "G", "S", "₺" };
            var icon = new LabelControl { Text = iconText[column], AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
            icon.Appearance.BackColor = iconColors[column];
            icon.Appearance.ForeColor = iconTextColors[column];
            icon.Appearance.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            icon.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            icon.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            icon.Appearance.Options.UseBackColor = true;
            icon.Appearance.Options.UseForeColor = true;
            icon.Appearance.Options.UseFont = true;
            var title = MakeLabel(captions[column], ThemeManager.SecondaryText, 9.5F, FontStyle.Regular);
            title.Dock = DockStyle.Fill;
            EnableWrap(title);
            title.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            var arrow = MakeLabel("↗", ColorTranslator.FromHtml("#9298AA"), 10F, FontStyle.Regular);
            arrow.Dock = DockStyle.Fill;
            arrow.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            heading.Controls.Add(icon, 0, 0);
            heading.Controls.Add(title, 1, 0);
            heading.Controls.Add(arrow, 2, 0);
            var value = MakeLabel("—", column == 1 ? ThemeManager.Success : ThemeManager.PrimaryText, 20F, FontStyle.Bold);
            value.Dock = DockStyle.Fill;
            value.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _kpiValues[column] = value;
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(value, 0, 1);
            card.Controls.Add(layout);
            _kpis.Controls.Add(card);
        }
    }

    private Control BuildChartCard()
    {
        var card = CreateCard(new Padding(18, 14, 18, 13));
        card.Margin = new Padding(5, 0, 7, 9);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ThemeManager.Surface };
        layout.RowStyles.Add(_chartHeaderRow);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _chartHeader.BackColor = ThemeManager.Surface;
        var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        StyleTab(_weeklyTab, true);
        StyleTab(_revenueTab, false);
        tabs.Controls.AddRange([_weeklyTab, _revenueTab]);
        var modes = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        StyleTab(_lineTab, true);
        StyleTab(_barTab, false);
        modes.Controls.AddRange([_barTab, _lineTab]);
        _lineTab.TabIndex = 0;
        _barTab.TabIndex = 1;
        _chartHeader.Controls.AddRange([tabs, modes]);
        _chartTotal.Text = "—";
        _chartTotal.Appearance.ForeColor = ThemeManager.PrimaryText;
        _chartTotal.Appearance.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        _chartTotal.Appearance.Options.UseForeColor = true;
        _chartTotal.Appearance.Options.UseFont = true;
        ConfigureChart();
        layout.Controls.Add(_chartHeader, 0, 0);
        layout.Controls.Add(_chartTotal, 0, 1);
        layout.Controls.Add(_chart, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildAiCard()
    {
        var card = CreateCard(new Padding(20, 18, 20, 18));
        card.Margin = new Padding(7, 0, 5, 9);
        card.Appearance.BackColor = ThemeManager.AiSurface;
        card.Appearance.Options.UseBackColor = true;
        card.Paint += (_, e) =>
        {
            if (card.ClientSize.Width < 2 || card.ClientSize.Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new LinearGradientBrush(card.ClientRectangle, ThemeManager.AiSurface,
                ThemeManager.MutedViolet, 18F);
            e.Graphics.FillRectangle(brush, card.ClientRectangle);
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = ThemeManager.AiSurface, Padding = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(_aiSummaryRow);
        layout.RowStyles.Add(_aiStatusRow);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var heading = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        heading.Appearance.BackColor = ThemeManager.AiSurface;
        heading.Appearance.Options.UseBackColor = true;
        var title = MakeLabel("Pulse AI", Color.White, 12F, FontStyle.Bold);
        title.Dock = DockStyle.Left;
        var model = MakeLabel("GEMINI", ColorTranslator.FromHtml("#C8BFFF"), 8F, FontStyle.Bold);
        model.Dock = DockStyle.Right;
        heading.Controls.Add(model);
        heading.Controls.Add(title);
        var wave = new WaveVisualizer { Dock = DockStyle.Fill, BackColor = ThemeManager.AiSurface, TabStop = false };
        _aiSummary.Text = "Önümüzdeki 7 gün içinde üyeliği sona erecek kayıtları takip edin.";
        _aiSummary.Dock = DockStyle.Fill;
        _aiSummary.Appearance.ForeColor = Color.White;
        _aiSummary.Appearance.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold);
        _aiSummary.Appearance.Options.UseForeColor = true;
        _aiSummary.Appearance.Options.UseFont = true;
        EnableWrap(_aiSummary);
        _aiStatus.Text = "Gemini’den güncel işletme analizi almak için seçin.";
        _aiStatus.Dock = DockStyle.Fill;
        _aiStatus.Appearance.ForeColor = ColorTranslator.FromHtml("#D0CBE7");
        _aiStatus.Appearance.Font = new Font("Segoe UI", 8.5F);
        _aiStatus.Appearance.Options.UseForeColor = true;
        _aiStatus.Appearance.Options.UseFont = true;
        EnableWrap(_aiStatus);
        ThemeManager.ApplySecondaryButton(_askAi);
        _askAi.Dock = DockStyle.Fill;
        _askAi.Appearance.BackColor = ColorTranslator.FromHtml("#302A50");
        _askAi.Appearance.ForeColor = Color.White;
        _askAi.Appearance.BorderColor = ColorTranslator.FromHtml("#665C91");
        _askAi.Appearance.Options.UseBackColor = true;
        _askAi.Appearance.Options.UseForeColor = true;
        _askAi.Appearance.Options.UseBorderColor = true;
        _askAi.AppearanceHovered.BackColor = ColorTranslator.FromHtml("#403765");
        _askAi.AppearanceHovered.Options.UseBackColor = true;
        _askAi.AppearancePressed.BackColor = ColorTranslator.FromHtml("#17132F");
        _askAi.AppearancePressed.Options.UseBackColor = true;
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(wave, 0, 1);
        layout.Controls.Add(_aiSummary, 0, 2);
        layout.Controls.Add(_aiStatus, 0, 3);
        layout.Controls.Add(_askAi, 0, 4);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildRenewalCard()
    {
        var card = CreateCard(new Padding(18, 14, 18, 12));
        card.Margin = new Padding(5, 0, 7, 2);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = ThemeManager.Surface };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(CardHeader("Yenileme takibi", "Tümünü gör", () => _navigate("Memberships")), 0, 0);
        layout.Controls.Add(_renewalRows, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildQuickEntryCard()
    {
        var card = CreateCard(new Padding(18, 14, 18, 12));
        card.Margin = new Padding(7, 0, 5, 2);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = ThemeManager.Surface };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var header = CardHeader("Hızlı giriş", "Giriş / Çıkış", () => _navigate("Attendance"));
        header.AccessibleName = "Hızlı giriş; üyeyi seçip giriş kaydı oluşturun";
        var entry = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = ThemeManager.Surface };
        entry.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        entry.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        entry.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        _quickMember.AccessibleName = "Üye seçin";
        _quickMember.Properties.NullText = "Ad veya üye seçin";
        _quickMember.Properties.ShowHeader = false;
        _quickMember.Properties.SearchMode = DevExpress.XtraEditors.Controls.SearchMode.AutoSearch;
        _quickMember.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(MemberDto.FullName), "Üye"));
        _quickMember.Dock = DockStyle.Fill;
        _quickMember.Margin = new Padding(0, 3, 7, 3);
        _quickCheckIn.Dock = DockStyle.Fill;
        _quickCheckIn.Margin = new Padding(0, 2, 0, 2);
        ThemeManager.ApplyPrimaryButton(_quickCheckIn);
        entry.Controls.Add(_quickMember, 0, 0);
        entry.Controls.Add(_quickCheckIn, 1, 0);
        _recentRows.Padding = new Padding(0, 6, 0, 0);
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(entry, 0, 1);
        layout.Controls.Add(_quickStatus, 0, 2);
        layout.Controls.Add(RecentHeader(), 0, 3);
        card.Controls.Add(layout);
        return card;
    }

    private Control RecentHeader()
    {
        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = ThemeManager.Surface };
        split.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        split.Controls.Add(CardHeader("Son girişler", "Tümü", () => _navigate("Attendance")), 0, 0);
        split.Controls.Add(_recentRows, 0, 1);
        return split;
    }

    private static PanelControl CardHeader(string titleText, string linkText, Action action)
    {
        var header = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        header.Appearance.BackColor = ThemeManager.Surface;
        header.Appearance.Options.UseBackColor = true;
        var title = MakeLabel(titleText, ThemeManager.PrimaryText, 11F, FontStyle.Bold);
        title.AutoSizeMode = LabelAutoSizeMode.None;
        title.Dock = DockStyle.Fill;
        EnableWrap(title);
        title.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        var link = new SimpleButton { Text = linkText, Dock = DockStyle.Right, Width = 96, AccessibleRole = AccessibleRole.PushButton };
        link.Appearance.BackColor = ThemeManager.Surface;
        link.Appearance.ForeColor = ThemeManager.Accent;
        link.Appearance.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
        link.Appearance.Options.UseBackColor = true;
        link.Appearance.Options.UseForeColor = true;
        link.Appearance.Options.UseFont = true;
        link.AppearanceHovered.ForeColor = ThemeManager.AccentHover;
        link.AppearanceHovered.Options.UseForeColor = true;
        link.Click += (_, _) => action();
        header.Controls.Add(title);
        header.Controls.Add(link);
        return header;
    }

    private static void EnableWrap(LabelControl label)
    {
        label.Appearance.Options.UseTextOptions = true;
        label.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
    }

    private static void FitRowText(LabelControl label)
    {
        label.AutoSizeMode = LabelAutoSizeMode.None;
        label.Dock = DockStyle.Fill;
        label.Appearance.Options.UseTextOptions = true;
        label.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
        label.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        label.ToolTip = label.Text;
    }

    private static PanelControl CreateCard(Padding padding)
    {
        var card = new DashboardCard { Dock = DockStyle.Fill, Padding = padding, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        ThemeManager.ApplyCard(card);
        return card;
    }

    private static LabelControl MakeLabel(string text, Color color, float size, FontStyle style) => new()
    {
        Text = text,
        Appearance = { ForeColor = color, Font = new Font("Segoe UI", size, style), Options = { UseForeColor = true, UseFont = true } }
    };

    private void ConfigureChart()
    {
        // The card reserves room for both axes, including when the dashboard scrolls.
        _chart.AutoLayout = false;
        _chart.Legend.Visibility = DefaultBoolean.False;
        _chart.BorderOptions.Visibility = DefaultBoolean.False;
        if (_chart.Diagram is XYDiagram diagram)
        {
            diagram.DefaultPane.BackColor = ThemeManager.Surface;
            diagram.DefaultPane.FillStyle.FillMode = FillMode.Solid;
            diagram.AxisX.Label.TextColor = ThemeManager.SecondaryText;
            diagram.AxisY.Label.TextColor = ThemeManager.SecondaryText;
        }
    }

    private void RenderChart()
    {
        StyleTab(_weeklyTab, !_showRevenue);
        StyleTab(_revenueTab, _showRevenue);
        StyleTab(_lineTab, !_showBars);
        StyleTab(_barTab, _showBars);
        _chart.Series.Clear();
        if (_data is null) return;
        var title = _showRevenue ? "Gelir" : "Salon yoğunluğu";
        var series = new Series(title, _showBars ? ViewType.Bar : ViewType.Spline);
        if (_showRevenue)
        {
            foreach (var item in _data.MonthlySeries)
                series.Points.Add(new SeriesPoint(item.MonthStart.ToDateTime(TimeOnly.MinValue).ToString("MMM yy", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), (double)item.Amount));
            _chartTotal.Text = $"{_data.MonthlySeries.Sum(item => item.Amount):N0} ₺  ·  Son 6 ay";
        }
        else
        {
            foreach (var item in _data.WeeklyVisits)
                series.Points.Add(new SeriesPoint(item.Date.ToDateTime(TimeOnly.MinValue).ToString("ddd", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), item.Count));
            _chartTotal.Text = $"{_data.WeeklyVisits.Sum(item => item.Count):N0} giriş  ·  Geçen 7 gün";
        }
        series.ArgumentScaleType = ScaleType.Qualitative;
        series.LabelsVisibility = DefaultBoolean.False;
        _chart.Series.Add(series);
        if (series.View is SideBySideBarSeriesView bars)
        {
            bars.Color = ThemeManager.Accent;
            bars.FillStyle.FillMode = FillMode.Solid;
        }
        if (series.View is SplineSeriesView spline)
        {
            spline.Color = ThemeManager.Accent;
            spline.LineStyle.Thickness = 3;
        }
        if (_chart.Diagram is XYDiagram diagram)
        {
            diagram.AxisX.Label.TextColor = ThemeManager.SecondaryText;
            diagram.AxisY.Label.TextColor = ThemeManager.SecondaryText;
        }
    }

    private static void StyleTab(SimpleButton button, bool selected)
    {
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        button.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        button.Appearance.BackColor = selected ? ThemeManager.Selected : ThemeManager.Surface;
        button.Appearance.ForeColor = selected ? ThemeManager.Accent : ThemeManager.SecondaryText;
        button.Appearance.Font = new Font("Segoe UI Semibold", 8F, selected ? FontStyle.Bold : FontStyle.Regular);
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseFont = true;
        button.AppearanceHovered.BackColor = ThemeManager.Hover;
        button.AppearanceHovered.Options.UseBackColor = true;
        button.AppearancePressed.BackColor = ThemeManager.Selected;
        button.AppearancePressed.Options.UseBackColor = true;
        button.AccessibleRole = AccessibleRole.PushButton;
    }

    public async Task OnNavigatedToAsync(CancellationToken ct)
    {
        if (_loading || IsDisposed) return;
        _loading = true;
        _quickCheckIn.Enabled = false;
        _quickStatus.Text = "Veriler yükleniyor…";
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dashboardService = scope.ServiceProvider.GetRequiredService<DashboardService>();
            var data = await dashboardService.GetAsync(linked.Token);
            linked.Token.ThrowIfCancellationRequested();
            var members = await scope.ServiceProvider.GetRequiredService<MemberService>().ListAsync(null, linked.Token);
            linked.Token.ThrowIfCancellationRequested();
            if (IsDisposed) return;
            _data = data;
            _showConnectionState(true);
            _showPeakWindow(data.PeakVisitWindow);
            ConfigureQuickMembers(members.Where(member => member.IsActive).ToArray());
            Render(data);
            _quickStatus.Text = "Üye seçip giriş kaydı oluşturun.";
            _quickStatus.Appearance.ForeColor = ThemeManager.SecondaryText;
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested) { }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            _showConnectionState(false);
            _quickStatus.Text = "Veritabanı bilgileri yüklenemedi.";
            _quickStatus.Appearance.ForeColor = ThemeManager.Error;
            UiErrorPresenter.Show(this, exception);
        }
        finally
        {
            _loading = false;
            if (!IsDisposed) _quickCheckIn.Enabled = !_busy && _quickMember.EditValue is long;
        }
    }

    private void ConfigureQuickMembers(IReadOnlyList<MemberDto> members)
    {
        var selectedId = _quickMember.EditValue is long id ? id : (long?)null;
        _quickMember.Properties.DataSource = members;
        _quickMember.Properties.ValueMember = nameof(MemberDto.Id);
        _quickMember.Properties.DisplayMember = nameof(MemberDto.FullName);
        _quickMember.EditValue = members.FirstOrDefault(member => member.Id == selectedId)?.Id;
        _quickCheckIn.Enabled = _quickMember.EditValue is long && !_busy;
        _quickMember.Properties.NullText = members.Count == 0 ? "Aktif üye bulunamadı" : "Giriş için üye seçin";
    }

    private void Render(DashboardDto data)
    {
        _kpiValues[0].Text = data.ActiveMemberCount.ToString("N0");
        _kpiValues[1].Text = data.TodayVisits.ToString("N0");
        _kpiValues[2].Text = data.ExpiringCount.ToString("N0");
        _kpiValues[3].Text = $"{data.MonthlyCollections:N0} ₺";
        _aiSummary.Text = data.ExpiringCount == 0
            ? "Önümüzdeki 7 gün içinde sona erecek üyelik bulunmuyor."
            : $"Önümüzdeki 7 gün içinde {data.ExpiringCount:N0} üyeliğin süresi doluyor.";
        _aiStatus.Text = "Bu özet veritabanı kayıtlarından hesaplandı. Gemini analizi için Asistana sor’u seçin.";
        RenderRenewals(data.ExpiringMemberships);
        RenderRecentVisits(data.RecentVisits);
        RenderChart();
    }

    private void RenderRenewals(IReadOnlyList<MembershipDto> memberships)
    {
        _renewalRows.SuspendLayout();
        ClearAndDispose(_renewalRows);
        var today = UiText.SalonTime(DateTimeOffset.UtcNow).Date;
        foreach (var membership in memberships.Take(5))
        {
            var days = Math.Max(0, membership.LastValidDay.DayNumber - DateOnly.FromDateTime(today).DayNumber);
            var row = new TableLayoutPanel { Height = LogicalToDeviceUnits(58), ColumnCount = 4, RowCount = 1, BackColor = ThemeManager.Surface, Margin = Padding.Empty, Padding = new Padding(0, LogicalToDeviceUnits(3), 0, LogicalToDeviceUnits(3)) };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(44)));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(82)));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(82)));
            var avatar = MakeInitials(membership.MemberName);
            var person = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = ThemeManager.Surface, Margin = Padding.Empty };
            person.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            person.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            var name = MakeLabel(membership.MemberName, ThemeManager.PrimaryText, 8.8F, FontStyle.Bold);
            var plan = MakeLabel(membership.PlanName, ThemeManager.SecondaryText, 7.8F, FontStyle.Regular);
            FitRowText(name);
            FitRowText(plan);
            person.Controls.Add(name, 0, 0);
            person.Controls.Add(plan, 0, 1);
            var remaining = MakeLabel(days == 0 ? "Bugün" : $"{days} gün kaldı", ColorTranslator.FromHtml("#97520C"), 8F, FontStyle.Bold);
            FitRowText(remaining);
            remaining.Appearance.BackColor = ColorTranslator.FromHtml("#FFF2D9");
            remaining.Appearance.Options.UseBackColor = true;
            remaining.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            remaining.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            var renew = new SimpleButton { Text = "Yenile", Dock = DockStyle.Fill, AccessibleName = $"{membership.MemberName} üyeliğini yenile" };
            ThemeManager.ApplySecondaryButton(renew);
            renew.Margin = new Padding(LogicalToDeviceUnits(4), 0, 0, 0);
            renew.Click += async (_, _) => await _openSale(membership.MemberId);
            row.Controls.Add(avatar, 0, 0);
            row.Controls.Add(person, 1, 0);
            row.Controls.Add(remaining, 2, 0);
            row.Controls.Add(renew, 3, 0);
            _renewalRows.Controls.Add(row);
        }
        if (memberships.Count == 0)
            _renewalRows.Controls.Add(MakeLabel("Yaklaşan üyelik bitişi yok.", ThemeManager.SecondaryText, 9F, FontStyle.Regular));
        ResizeRows(_renewalRows);
        _renewalRows.ResumeLayout();
    }

    private void RenderRecentVisits(IReadOnlyList<VisitDto> visits)
    {
        _recentRows.SuspendLayout();
        ClearAndDispose(_recentRows);
        foreach (var visit in visits.Take(4))
        {
            var row = new TableLayoutPanel { Height = LogicalToDeviceUnits(45), ColumnCount = 3, RowCount = 1, BackColor = ThemeManager.Surface, Margin = Padding.Empty, Padding = new Padding(0, LogicalToDeviceUnits(2), 0, LogicalToDeviceUnits(2)) };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(40)));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(54)));
            var mark = MakeInitials("↘", ThemeManager.Selected, ThemeManager.Accent);
            var name = MakeLabel(visit.MemberName, ThemeManager.PrimaryText, 8.5F, FontStyle.Bold);
            FitRowText(name);
            var time = MakeLabel(UiText.SalonTime(visit.CheckInAt).ToString("HH:mm"), ThemeManager.SecondaryText, 8F, FontStyle.Regular);
            FitRowText(time);
            time.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            row.Controls.Add(mark, 0, 0);
            row.Controls.Add(name, 1, 0);
            row.Controls.Add(time, 2, 0);
            _recentRows.Controls.Add(row);
        }
        if (visits.Count == 0)
            _recentRows.Controls.Add(MakeLabel("Henüz giriş kaydı bulunmuyor.", ThemeManager.SecondaryText, 8.5F, FontStyle.Regular));
        ResizeRows(_recentRows);
        _recentRows.ResumeLayout();
    }

    private static LabelControl MakeInitials(string name, Color? background = null, Color? foreground = null)
    {
        var initials = string.Join(string.Empty, name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));
        var label = new LabelControl { Text = initials, AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
        label.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        label.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        label.Appearance.BackColor = background ?? ThemeManager.Selected;
        label.Appearance.ForeColor = foreground ?? ThemeManager.Accent;
        label.Appearance.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
        label.Appearance.Options.UseBackColor = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.Options.UseFont = true;
        return label;
    }

    private static void ClearAndDispose(Control parent)
    {
        while (parent.Controls.Count > 0)
        {
            var child = parent.Controls[0];
            parent.Controls.RemoveAt(0);
            child.Dispose();
        }
    }

    private void ResizeRows(FlowLayoutPanel parent)
    {
        var width = Math.Max(1, parent.Width - parent.Padding.Horizontal - LogicalToDeviceUnits(20));
        foreach (var row in parent.Controls.OfType<TableLayoutPanel>())
            row.Width = width;
    }

    private async Task CheckInAsync()
    {
        if (_busy || _quickMember.EditValue is not long memberId) return;
        _busy = true;
        _quickCheckIn.Enabled = false;
        _quickMember.Enabled = false;
        _quickCheckIn.Text = "Kaydediliyor…";
        _quickStatus.Text = "Giriş kaydı veritabanına yazılıyor.";
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AttendanceService>().CheckInAsync(memberId, _lifetime.Token);
            _quickStatus.Text = "Giriş kaydı oluşturuldu.";
            _quickStatus.Appearance.ForeColor = ThemeManager.Success;
            await OnNavigatedToAsync(_lifetime.Token);
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
            {
                _quickStatus.Text = "Giriş kaydı oluşturulamadı.";
                _quickStatus.Appearance.ForeColor = ThemeManager.Error;
                UiErrorPresenter.Show(this, exception);
            }
        }
        finally
        {
            _busy = false;
            if (!IsDisposed)
            {
                _quickMember.Enabled = true;
                _quickCheckIn.Text = "Giriş";
                _quickCheckIn.Enabled = _quickMember.EditValue is long;
            }
        }
    }

    private async Task RunAiAnalysisAsync()
    {
        if (_busy || IsDisposed) return;
        _busy = true;
        _askAi.Enabled = false;
        _askAi.Text = "Gemini analiz ediyor…";
        _aiStatus.Text = "Yalnızca toplu işletme ölçümleri Gemini’ye gönderiliyor.";
        _aiSummary.Text = "Analiz hazırlanıyor…";
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var clock = scope.ServiceProvider.GetRequiredService<IClock>();
            var end = clock.Today;
            var start = end.AddDays(-29);
            var result = await scope.ServiceProvider.GetRequiredService<BusinessAnalysisService>()
                .AnalyzeAsync(start, end, _ => { }, _lifetime.Token);
            if (IsDisposed) return;
            _aiSummary.Text = result.Summary;
            _aiStatus.Text = result.Recommendations.FirstOrDefault() ?? result.Limitations;
        }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            _aiSummary.Text = exception switch
            {
                TimeoutException => UiText.Get("Analytics.Timeout"),
                AnalysisProviderException { Kind: AnalysisErrorKind.Authentication } => UiText.Get("Analytics.Auth"),
                AnalysisProviderException { Kind: AnalysisErrorKind.RateLimit } => UiText.Get("Analytics.Limit"),
                AnalysisProviderException { Kind: AnalysisErrorKind.ServiceUnavailable } => UiText.Get("Analytics.Busy"),
                EmptyAnalysisException => UiText.Get("Analytics.Empty"),
                _ => UiText.Get("Analytics.Error")
            };
            _aiStatus.Text = "Daha sonra yeniden deneyebilirsiniz.";
        }
        finally
        {
            _busy = false;
            if (!IsDisposed)
            {
                _askAi.Enabled = true;
                _askAi.Text = "Asistana sor";
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class WaveVisualizer : Control
    {
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 70 };
        private double _phase;

        public WaveVisualizer()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            _timer.Tick += (_, _) => { _phase += .08; Invalidate(); };
            VisibleChanged += (_, _) => { if (Visible) _timer.Start(); else _timer.Stop(); };
            Disposed += (_, _) => _timer.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var colors = new[] { Color.FromArgb(150, 130, 103, 255), Color.FromArgb(105, 72, 203, 242), Color.FromArgb(135, 214, 143, 255) };
            for (var wave = 0; wave < colors.Length; wave++)
            {
                var points = new PointF[80];
                for (var index = 0; index < points.Length; index++)
                {
                    var x = (float)index / (points.Length - 1) * ClientSize.Width;
                    var y = ClientSize.Height * (.52 + .19 * Math.Sin(index * .16 + _phase + wave * 1.7) + .08 * Math.Sin(index * .075 - _phase * .65));
                    points[index] = new PointF(x, (float)y);
                }
                using var pen = new Pen(colors[wave], wave == 0 ? 1.9F : 1.1F);
                e.Graphics.DrawCurve(pen, points, .28F);
            }
        }
    }

    private sealed class DashboardCard : PanelControl
    {
        private const int Radius = 14;

        public DashboardCard() => SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (ClientSize.Width <= 1 || ClientSize.Height <= 1) return;
            var previous = Region;
            using var path = RoundedPath(ClientRectangle);
            Region = new Region(path);
            previous?.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width <= 1 || ClientSize.Height <= 1) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = RoundedPath(ClientRectangle);
            using var pen = new Pen(ThemeManager.Border, 1F);
            e.Graphics.DrawPath(pen, path);
        }

        private static GraphicsPath RoundedPath(Rectangle bounds)
        {
            var path = new GraphicsPath();
            var diameter = Math.Min(Radius * 2, Math.Min(bounds.Width, bounds.Height));
            var arc = new Rectangle(bounds.X, bounds.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
