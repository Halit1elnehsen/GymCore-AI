using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using GymCore.Application.Dashboard;
using GymCore.Presentation.Common;
using GymCore.Presentation.Modules.Attendance;
using GymCore.Presentation.Modules.Analytics;
using GymCore.Presentation.Modules.Dashboard;
using GymCore.Presentation.Modules.Members;
using GymCore.Presentation.Modules.Memberships;
using GymCore.Presentation.Modules.Payments;
using GymCore.Presentation.Modules.Plans;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation;

public sealed class MainForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AccordionControl _navigation = new();
    private readonly PanelControl _contentHost = new();
    private readonly LabelControl _pageTitle = new();
    private readonly LabelControl _pageSubtitle = new();
    private readonly LabelControl _date = new();
    private readonly LabelControl _connection = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _peakHours = new();
    private readonly LabelControl _peakDetail = new();
    private readonly PanelControl[] _peakSegments = new PanelControl[24];
    private readonly Dictionary<string, Control> _pages = new(StringComparer.Ordinal);

    private readonly bool _demo;

    public MainForm(IServiceScopeFactory scopeFactory, bool demo)
    {
        _scopeFactory = scopeFactory;
        ThemeManager.ApplyForm(this);
        _demo = demo;
        Text = (demo ? "DEMO · " : "") + UiText.Get("App.Name");
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1040, 680);
        Size = new Size(1440, 900);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildLayout();
        _navigation.ElementClick += NavigationElementClick;
        Shown += (_, _) => Navigate("Dashboard");
    }

    private void BuildLayout()
    {
        var shell = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(0) };
        shell.Controls.Add(BuildWorkspace());
        shell.Controls.Add(BuildSidebar());
        Controls.Add(shell);
    }

    private Control BuildSidebar()
    {
        var sidebar = new PanelControl { Dock = DockStyle.Left, Width = 232, TabIndex = 0, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(0) };
        sidebar.Appearance.BackColor = ThemeManager.Sidebar;
        sidebar.Appearance.Options.UseBackColor = true;

        var brand = new PanelControl { Dock = DockStyle.Top, Height = 90, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(20, 16, 16, 12) };
        brand.Appearance.BackColor = ThemeManager.Sidebar;
        brand.Appearance.Options.UseBackColor = true;
        var mark = new LabelControl { Text = "///", AutoSizeMode = LabelAutoSizeMode.None, Bounds = new Rectangle(18, 17, 44, 42) };
        mark.Appearance.ForeColor = ThemeManager.Accent;
        mark.Appearance.Font = new Font("Segoe UI Semibold", 21F, FontStyle.Bold);
        mark.Appearance.Options.UseForeColor = true;
        mark.Appearance.Options.UseFont = true;
        var brandText = new LabelControl { Text = "GymCore AI", Location = new Point(65, 18), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(150, 25) };
        brandText.Appearance.ForeColor = ThemeManager.PrimaryText;
        brandText.Appearance.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        brandText.Appearance.Options.UseForeColor = true;
        brandText.Appearance.Options.UseFont = true;
        var tagline = new LabelControl { Text = _demo ? "SENTETİK DEMO" : "Salon yönetimi", Location = new Point(66, 44), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(150, 22) };
        tagline.Appearance.ForeColor = ThemeManager.SecondaryText;
        tagline.Appearance.Font = new Font("Segoe UI", 8F);
        tagline.Appearance.Options.UseForeColor = true;
        tagline.Appearance.Options.UseFont = true;
        brand.Controls.AddRange(new Control[] { mark, brandText, tagline });

        ConfigureNavigation();
        _navigation.Dock = DockStyle.Fill;
        _navigation.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _navigation.BackColor = ThemeManager.Sidebar;
        _navigation.ForeColor = ThemeManager.SecondaryText;
        _navigation.TabStop = true;
        _navigation.TabIndex = 0;
        _navigation.GroupHeight = 32;
        _navigation.ItemHeight = 38;
        _navigation.AllowItemSelection = true;
        _navigation.ExpandGroupOnHeaderClick = true;
        _navigation.Appearance.Item.Normal.BackColor = ThemeManager.Sidebar;
        _navigation.Appearance.Item.Normal.ForeColor = ThemeManager.SecondaryText;
        _navigation.Appearance.Item.Normal.Options.UseBackColor = true;
        _navigation.Appearance.Item.Normal.Options.UseForeColor = true;
        _navigation.Appearance.Item.Hovered.BackColor = ThemeManager.Hover;
        _navigation.Appearance.Item.Hovered.ForeColor = ThemeManager.Accent;
        _navigation.Appearance.Item.Hovered.Options.UseBackColor = true;
        _navigation.Appearance.Item.Hovered.Options.UseForeColor = true;
        _navigation.Appearance.Item.Pressed.BackColor = ThemeManager.Accent;
        _navigation.Appearance.Item.Pressed.ForeColor = Color.White;
        _navigation.Appearance.Item.Pressed.Options.UseBackColor = true;
        _navigation.Appearance.Item.Pressed.Options.UseForeColor = true;
        _navigation.Appearance.Group.Normal.BackColor = ThemeManager.Sidebar;
        _navigation.Appearance.Group.Normal.Options.UseBackColor = true;
        _navigation.Appearance.Group.Normal.ForeColor = ThemeManager.SecondaryText;
        _navigation.Appearance.Group.Normal.Options.UseForeColor = true;

        var footer = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 244, ColumnCount = 1, RowCount = 3, Padding = new Padding(16, 0, 16, 8), BackColor = ThemeManager.Sidebar };
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var peak = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12, 10, 10, 6), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        peak.Appearance.BackColor = ThemeManager.Soft;
        peak.Appearance.Options.UseBackColor = true;
        var peakTitle = new LabelControl { Text = "Yoğun saatler", Dock = DockStyle.Top, Height = 20 };
        peakTitle.Appearance.ForeColor = ThemeManager.SecondaryText;
        peakTitle.Appearance.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
        peakTitle.Appearance.Options.UseForeColor = true;
        peakTitle.Appearance.Options.UseFont = true;
        _peakHours.Text = "Veri bekleniyor";
        _peakHours.Dock = DockStyle.Top;
        _peakHours.Height = 28;
        _peakHours.Appearance.ForeColor = ThemeManager.PrimaryText;
        _peakHours.Appearance.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        _peakHours.Appearance.Options.UseForeColor = true;
        _peakHours.Appearance.Options.UseFont = true;
        var meter = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 15, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty };
        for (var index = 0; index < _peakSegments.Length; index++)
        {
            var segment = new PanelControl { Width = 5, Height = 12, Margin = new Padding(1, 1, 1, 0), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
            segment.Appearance.BackColor = ThemeManager.Border;
            segment.Appearance.Options.UseBackColor = true;
            _peakSegments[index] = segment;
            meter.Controls.Add(segment);
        }
        _peakDetail.Text = "Son 30 günde ziyaret verisi yok";
        _peakDetail.Dock = DockStyle.Top;
        _peakDetail.Height = 22;
        _peakDetail.Appearance.ForeColor = ThemeManager.SecondaryText;
        _peakDetail.Appearance.Font = new Font("Segoe UI", 8F);
        _peakDetail.Appearance.Options.UseForeColor = true;
        _peakDetail.Appearance.Options.UseFont = true;
        peak.Controls.AddRange([_peakDetail, meter, _peakHours, peakTitle]);

        var profile = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(2, 8, 2, 2) };
        profile.Appearance.BackColor = ThemeManager.Sidebar;
        profile.Appearance.Options.UseBackColor = true;
        var avatar = new LabelControl { Text = "GC", AutoSizeMode = LabelAutoSizeMode.None, Bounds = new Rectangle(2, 9, 36, 36) };
        avatar.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        avatar.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        avatar.Appearance.BackColor = ThemeManager.AiSurface;
        avatar.Appearance.ForeColor = Color.White;
        avatar.Appearance.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        avatar.Appearance.Options.UseBackColor = true;
        avatar.Appearance.Options.UseForeColor = true;
        avatar.Appearance.Options.UseFont = true;
        var profileName = new LabelControl { Text = "GymCore AI", Location = new Point(48, 8), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(145, 19) };
        profileName.Appearance.ForeColor = ThemeManager.PrimaryText;
        profileName.Appearance.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
        profileName.Appearance.Options.UseForeColor = true;
        profileName.Appearance.Options.UseFont = true;
        var profileRole = new LabelControl { Text = _demo ? "SENTETİK DEMO" : "Salon yönetimi", Location = new Point(48, 28), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(145, 19) };
        profileRole.Appearance.ForeColor = ThemeManager.SecondaryText;
        profileRole.Appearance.Font = new Font("Segoe UI", 8F);
        profileRole.Appearance.Options.UseForeColor = true;
        profileRole.Appearance.Options.UseFont = true;
        profile.Controls.AddRange([avatar, profileName, profileRole]);
        _connection.Text = UiText.Get("Common.Loading");
        _connection.Appearance.Font = new Font("Segoe UI", 8.5F);
        _connection.Appearance.Options.UseFont = true;
        footer.Controls.Add(peak, 0, 0);
        footer.Controls.Add(profile, 0, 1);
        footer.Controls.Add(_connection, 0, 2);
        sidebar.Controls.Add(_navigation);
        sidebar.Controls.Add(footer);
        sidebar.Controls.Add(brand);
        return sidebar;
    }

    private void ConfigureNavigation()
    {
        var overview = Item("Nav.Dashboard", "Dashboard");
        var management = Group("Shell.Management");
        management.Elements.Add(Item("Nav.Members", "Members"));
        management.Elements.Add(Item("Nav.Plans", "Plans"));
        management.Elements.Add(Item("Nav.Memberships", "Memberships"));
        management.Elements.Add(Item("Nav.Payments", "Payments"));
        management.Elements.Add(Item("Nav.Attendance", "Attendance"));
        var analysis = Group("Shell.Analysis");
        analysis.Elements.Add(Item("Nav.Analytics", "Analytics"));
        _navigation.Elements.AddRange(new[] { overview, management, analysis });
    }

    private static AccordionControlElement Group(string resourceKey) => new()
    {
        Text = UiText.Get(resourceKey), Style = ElementStyle.Group, Expanded = false, Enabled = true
    };

    private static AccordionControlElement Item(string resourceKey, string route) => new()
    {
        Text = UiText.Get(resourceKey), Style = ElementStyle.Item, Tag = route
    };

    private Control BuildWorkspace()
    {
        var workspace = new PanelControl { TabIndex = 1, Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(0) };
        workspace.Appearance.BackColor = ThemeManager.Canvas;
        workspace.Appearance.Options.UseBackColor = true;
        var header = new PanelControl { Dock = DockStyle.Top, Height = 96, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(30, 12, 28, 12) };
        header.Appearance.BackColor = ThemeManager.Canvas;
        header.Appearance.Options.UseBackColor = true;
        var headings = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = ThemeManager.Canvas };
        headings.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        headings.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        _pageTitle.AutoSizeMode = LabelAutoSizeMode.None;
        _pageTitle.Dock = DockStyle.Fill;
        _pageTitle.Margin = Padding.Empty;
        _pageTitle.Appearance.Font = new Font("Segoe UI Semibold", 23F, FontStyle.Bold);
        _pageTitle.Appearance.ForeColor = ThemeManager.PrimaryText;
        _pageTitle.Appearance.Options.UseFont = true;
        _pageTitle.Appearance.Options.UseForeColor = true;
        _pageSubtitle.AutoSizeMode = LabelAutoSizeMode.None;
        _pageSubtitle.Dock = DockStyle.Fill;
        _pageSubtitle.Margin = new Padding(2, 0, 0, 0);
        _pageSubtitle.Appearance.Font = new Font("Segoe UI", 9F);
        _pageSubtitle.Appearance.ForeColor = ThemeManager.SecondaryText;
        _pageSubtitle.Appearance.Options.UseFont = true;
        _pageSubtitle.Appearance.Options.UseForeColor = true;
        _date.Visible = false;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 14, 0, 0) };
        var pdf = new SimpleButton { Text = "PDF raporu", Size = new Size(112, 42), Margin = new Padding(0, 0, 10, 0),
            AccessibleName = "Son 30 günün toplu PDF raporunu kaydet" };
        ThemeManager.ApplySecondaryButton(pdf);
        pdf.Click += async (_, _) =>
        {
            using var dialog = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", DefaultExt = "pdf",
                FileName = (_demo ? "Demo-" : "") + $"GymCore-{DateTime.Now:yyyyMMdd-HHmmss}.pdf",
                Title = "Son 30 gün · Yeni bir PDF dosyası seçin", OverwritePrompt = false };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            pdf.Enabled = false;
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var today = scope.ServiceProvider.GetRequiredService<GymCore.Application.Abstractions.IClock>().Today;
                var bytes = await scope.ServiceProvider.GetRequiredService<GymCore.Application.Reports.GymReportService>()
                    .GenerateSummaryPdfAsync(today.AddDays(-29), today, CancellationToken.None);
                await using (var file = new FileStream(dialog.FileName, FileMode.CreateNew, FileAccess.Write))
                    await file.WriteAsync(bytes);
                XtraMessageBox.Show(this, "PDF kaydedildi.", Text);
            }
            catch (IOException) { XtraMessageBox.Show(this, "Kayıt başarısız. Yeni bir dosya adı ve yazılabilir bir konum seçin.", Text); }
            catch (Exception ex) { UiErrorPresenter.Show(this, ex); }
            finally { if (!pdf.IsDisposed) pdf.Enabled = true; }
        };
        var addMember = new SimpleButton { Text = "+  Yeni üye", Size = new Size(116, 42), Margin = Padding.Empty, AccessibleName = "Yeni üye kaydı oluştur" };
        ThemeManager.ApplyPrimaryButton(addMember);
        addMember.Click += async (_, _) =>
        {
            Navigate("Members");
            if (_pages["Members"] is MemberView members)
                await members.OpenAddMemberAsync();
        };
        actions.Controls.AddRange([pdf, addMember]);
        headings.Controls.Add(_pageTitle, 0, 0);
        headings.Controls.Add(_pageSubtitle, 0, 1);
        header.Controls.AddRange([headings, actions]);

        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _contentHost.Padding = new Padding(24, 0, 24, 18);
        _contentHost.Appearance.BackColor = ThemeManager.Canvas;
        _contentHost.Appearance.Options.UseBackColor = true;
        workspace.Controls.Add(_contentHost);
        workspace.Controls.Add(header);
        return workspace;
    }

    private void NavigationElementClick(object? sender, ElementClickEventArgs e)
    {
        if (e.Element?.Tag is string route)
            Navigate(route);
    }

    private async Task OpenSaleAsync(long memberId)
    {
        var page = (MembershipView)ShowPage("Memberships");
        await page.OnNavigatedToAsync(CancellationToken.None);
        if (page.Visible && !page.IsDisposed) await page.OpenSaleAsync(memberId);
    }

    private void Navigate(string route)
    {
        if (ShowPage(route) is INavigationAware refreshable)
            _ = refreshable.OnNavigatedToAsync(CancellationToken.None);
    }

    private Control ShowPage(string route)
    {
        if (!_pages.TryGetValue(route, out var page))
        {
            page = CreatePage(route);
            page.Dock = DockStyle.Fill;
            _pages.Add(route, page);
            _contentHost.Controls.Add(page);
        }
        foreach (Control existing in _contentHost.Controls)
            existing.Visible = ReferenceEquals(existing, page);

        _pageTitle.Text = UiText.Get($"Nav.{route}");
        var localNow = UiText.SalonTime(DateTimeOffset.UtcNow);
        _pageSubtitle.Text = localNow.ToString("d MMMM yyyy dddd · HH:mm", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
        var parent = _navigation.Elements.FirstOrDefault(group =>
            group.Elements.Any(item => item.Tag as string == route));
        if (parent is not null) parent.Expanded = true;
        var selected = (parent?.Elements ?? _navigation.Elements)
            .FirstOrDefault(item => item.Tag as string == route);
        if (selected is not null)
            _navigation.SelectedElement = selected;
        return page;
    }

    private void ShowConnectionState(bool connected)
    {
        _connection.Text = "●  " + UiText.Get(connected ? "Shell.DatabaseConnected" : "Shell.DatabaseDisconnected");
        _connection.Appearance.ForeColor = connected ? ThemeManager.Success : ThemeManager.Error;
    }

    private Control CreatePage(string route) => route switch
    {
        "Dashboard" => new DashboardView(_scopeFactory, ShowConnectionState, Navigate, UpdatePeakVisitWindow, OpenSaleAsync),
        "Members" => new MemberView(_scopeFactory, OpenSaleAsync),
        "Plans" => new PlanView(_scopeFactory),
        "Memberships" => new MembershipView(_scopeFactory),
        "Payments" => new PaymentView(_scopeFactory),
        "Attendance" => new AttendanceView(_scopeFactory),
        "Analytics" => new AnalyticsView(_scopeFactory),
        _ => new PagePlaceholder(UiText.Get("Shell.RouteInProgress"))
    };

    private void UpdatePeakVisitWindow(PeakVisitWindowDto peak)
    {
        _peakHours.Text = peak.TotalVisits == 0
            ? "Veri bekleniyor"
            : $"{peak.StartHour:00}:00–{(peak.StartHour + 2) % 24:00}:00";
        _peakDetail.Text = peak.TotalVisits == 0
            ? "Son 30 günde ziyaret verisi yok"
            : $"Son 30 gün · ziyaretlerin %{peak.PercentOfVisits}’i";
        var filled = (int)Math.Round(peak.PercentOfVisits * _peakSegments.Length / 100d, MidpointRounding.AwayFromZero);
        foreach (var (segment, index) in _peakSegments.Select((control, index) => (control, index)))
        {
            segment.Appearance.BackColor = index < filled ? ThemeManager.Accent : ThemeManager.Border;
            segment.Appearance.Options.UseBackColor = true;
        }
    }
}

internal sealed class PagePlaceholder : XtraUserControl
{
    public PagePlaceholder(string message)
    {
        Dock = DockStyle.Fill;
        var label = new LabelControl { Text = message, Dock = DockStyle.Fill };
        label.Appearance.ForeColor = ThemeManager.SecondaryText;
        label.Appearance.Font = new Font("Segoe UI", 11F);
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.Options.UseFont = true;
        Controls.Add(label);
    }
}
