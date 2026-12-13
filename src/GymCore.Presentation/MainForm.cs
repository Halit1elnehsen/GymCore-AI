using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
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
    private readonly Dictionary<string, Control> _pages = new(StringComparer.Ordinal);

    public MainForm(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        ThemeManager.ApplyForm(this);
        Text = UiText.Get("App.Name");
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

        var brand = new PanelControl { Dock = DockStyle.Top, Height = 80, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(20, 16, 16, 12) };
        brand.Appearance.BackColor = ThemeManager.Sidebar;
        brand.Appearance.Options.UseBackColor = true;
        var mark = new LabelControl { Text = "GC", AutoSizeMode = LabelAutoSizeMode.None, Bounds = new Rectangle(20, 18, 42, 42) };
        mark.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        mark.Appearance.BackColor = ThemeManager.Accent;
        mark.Appearance.ForeColor = ColorTranslator.FromHtml("#20150E");
        mark.Appearance.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
        mark.Appearance.Options.UseBackColor = true;
        mark.Appearance.Options.UseForeColor = true;
        mark.Appearance.Options.UseFont = true;
        var brandText = new LabelControl { Text = UiText.Get("App.Name"), Location = new Point(68, 16), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(160, 24) };
        brandText.Appearance.ForeColor = ThemeManager.PrimaryText;
        brandText.Appearance.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        brandText.Appearance.Options.UseForeColor = true;
        brandText.Appearance.Options.UseFont = true;
        var tagline = new LabelControl { Text = UiText.Get("App.Tagline"), Location = new Point(68, 42), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(160, 22) };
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
        _navigation.Appearance.Item.Hovered.BackColor = ColorTranslator.FromHtml("#2A2A2A");
        _navigation.Appearance.Item.Hovered.ForeColor = ThemeManager.PrimaryText;
        _navigation.Appearance.Item.Hovered.Options.UseBackColor = true;
        _navigation.Appearance.Item.Hovered.Options.UseForeColor = true;
        _navigation.Appearance.Item.Pressed.BackColor = ThemeManager.Accent;
        _navigation.Appearance.Item.Pressed.ForeColor = ColorTranslator.FromHtml("#20150E");
        _navigation.Appearance.Item.Pressed.Options.UseBackColor = true;
        _navigation.Appearance.Item.Pressed.Options.UseForeColor = true;
        _navigation.Appearance.Group.Normal.BackColor = ThemeManager.Sidebar;
        _navigation.Appearance.Group.Normal.Options.UseBackColor = true;
        _navigation.Appearance.Group.Normal.ForeColor = ColorTranslator.FromHtml("#8E8E8E");
        _navigation.Appearance.Group.Normal.Options.UseForeColor = true;

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 48, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(16, 10, 8, 8) };
        footer.Appearance.BackColor = ThemeManager.Sidebar;
        footer.Appearance.Options.UseBackColor = true;
        _connection.Text = UiText.Get("Common.Loading");
        _connection.Appearance.Font = new Font("Segoe UI", 8.5F);
        _connection.Appearance.Options.UseFont = true;
        footer.Controls.Add(_connection);
        sidebar.Controls.Add(_navigation);
        sidebar.Controls.Add(footer);
        sidebar.Controls.Add(brand);
        return sidebar;
    }

    private void ConfigureNavigation()
    {
        var overview = Group("Shell.Overview");
        overview.Elements.Add(Item("Nav.Dashboard", "Dashboard"));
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
        Text = UiText.Get(resourceKey), Style = ElementStyle.Group, Expanded = true, Enabled = false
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
        var header = new PanelControl { Dock = DockStyle.Top, Height = 88, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(28, 18, 28, 12) };
        header.Appearance.BackColor = ThemeManager.Canvas;
        header.Appearance.Options.UseBackColor = true;
        _pageTitle.Location = new Point(30, 12);
        _pageTitle.Size = new Size(740, 34);
        _pageTitle.Appearance.Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold);
        _pageTitle.Appearance.ForeColor = ThemeManager.PrimaryText;
        _pageTitle.Appearance.Options.UseFont = true;
        _pageTitle.Appearance.Options.UseForeColor = true;
        _pageSubtitle.Location = new Point(32, 54);
        _pageSubtitle.Size = new Size(740, 24);
        _pageSubtitle.Appearance.Font = new Font("Segoe UI", 9F);
        _pageSubtitle.Appearance.ForeColor = ThemeManager.SecondaryText;
        _pageSubtitle.Appearance.Options.UseFont = true;
        _pageSubtitle.Appearance.Options.UseForeColor = true;
        _date.Dock = DockStyle.Right;
        _date.Width = 250;
        _date.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _date.Appearance.ForeColor = ThemeManager.SecondaryText;
        _date.Appearance.Options.UseForeColor = true;
        header.Controls.AddRange(new Control[] { _pageTitle, _pageSubtitle, _date });

        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _contentHost.Padding = new Padding(16, 0, 16, 16);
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

    private void Navigate(string route)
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
        _pageSubtitle.Text = UiText.Get("Shell.PageSubtitle");
        _date.Text = UiText.SalonTime(DateTimeOffset.UtcNow).ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.CurrentCulture);
        var selected = _navigation.Elements.SelectMany(group => group.Elements)
            .FirstOrDefault(item => item.Tag as string == route);
        if (selected is not null)
            _navigation.SelectedElement = selected;
        if (page is INavigationAware refreshable)
            _ = refreshable.OnNavigatedToAsync(CancellationToken.None);
    }

    private void ShowConnectionState(bool connected)
    {
        _connection.Text = "●  " + UiText.Get(connected ? "Shell.DatabaseConnected" : "Shell.DatabaseDisconnected");
        _connection.Appearance.ForeColor = connected ? ThemeManager.Success : ThemeManager.Error;
    }

    private Control CreatePage(string route) => route switch
    {
        "Dashboard" => new DashboardView(_scopeFactory, ShowConnectionState),
        "Members" => new MemberView(_scopeFactory),
        "Plans" => new PlanView(_scopeFactory),
        "Memberships" => new MembershipView(_scopeFactory),
        "Payments" => new PaymentView(_scopeFactory),
        "Attendance" => new AttendanceView(_scopeFactory),
        "Analytics" => new AnalyticsView(_scopeFactory),
        _ => new PagePlaceholder(UiText.Get("Shell.RouteInProgress"))
    };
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
