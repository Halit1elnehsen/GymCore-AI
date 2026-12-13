using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Dashboard;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Dashboard;

public sealed class DashboardView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TableLayoutPanel _cards = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 4, 0, 4) };
    private readonly LabelControl[] _values = new LabelControl[4];
    private readonly ChartControl _revenueChart = new() { Dock = DockStyle.Fill, BackColor = ThemeManager.Canvas };
    private readonly ChartControl _statusChart = new() { Dock = DockStyle.Fill, BackColor = ThemeManager.Canvas };
    private readonly GridControl _expiringGrid = new();
    private readonly GridView _expiringView = new();
    private readonly GridControl _recentGrid = new();
    private readonly GridView _recentView = new();
    private readonly LabelControl _lastUpdated = new();
    private readonly SimpleButton _refresh = new() { Text = UiText.Get("Common.Refresh"), Width = 100, Height = 34 };
    private readonly Action<bool> _showConnectionState;
    private bool _loading;

    public DashboardView(IServiceScopeFactory scopeFactory, Action<bool> showConnectionState)
    {
        _scopeFactory = scopeFactory;
        _showConnectionState = showConnectionState;
        BuildLayout();
        _refresh.Click += async (_, _) => await OnNavigatedToAsync(_lifetime.Token);
        Disposed += (_, _) =>
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        };
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, BackColor = ThemeManager.Canvas, Padding = new Padding(0) };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        for (var column = 0; column < 4; column++)
        {
            _cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var card = new PanelControl { Padding = new Padding(12, 8, 8, 4), Dock = DockStyle.Fill, Margin = new Padding(6), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
            card.Appearance.BackColor = ThemeManager.Surface;
            card.Appearance.Options.UseBackColor = true;
            var title = new LabelControl { Text = UiText.Get($"Dashboard.Kpi{column + 1}"), Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 22 };
            title.Appearance.ForeColor = ThemeManager.SecondaryText;
            title.Appearance.Options.UseForeColor = true;
            _values[column] = new LabelControl { Text = "—", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _values[column].Appearance.ForeColor = column == 1 ? ThemeManager.Accent : ThemeManager.PrimaryText;
            _values[column].Appearance.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            _values[column].Appearance.Options.UseForeColor = true;
            _values[column].Appearance.Options.UseFont = true;
            card.Controls.AddRange(new Control[] { _values[column], title });
            _cards.Controls.Add(card, column, 0);
        }

        _revenueChart.TabStop = false;
        _statusChart.TabStop = false;
        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = ThemeManager.Canvas, Padding = new Padding(0, 0, 0, 8) };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        charts.Controls.Add(ChartPanel("Dashboard.RevenueTitle", _revenueChart), 0, 0);
        charts.Controls.Add(ChartPanel("Dashboard.StatusTitle", _statusChart), 1, 0);

        var lists = new TableLayoutPanel { TabIndex = 1, Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = ThemeManager.Canvas };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ConfigureGrid(_expiringGrid, _expiringView);
        ConfigureGrid(_recentGrid, _recentView);
        lists.Controls.Add(ChartPanel("Dashboard.ExpiringTitle", _expiringGrid), 0, 0);
        lists.Controls.Add(ChartPanel("Dashboard.RecentTitle", _recentGrid), 1, 0);

        var header = new PanelControl { TabIndex = 0, Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(8, 8, 8, 0) };
        header.Appearance.BackColor = ThemeManager.Canvas;
        header.Appearance.Options.UseBackColor = true;
        _lastUpdated.Location = new Point(8, 10);
        _lastUpdated.Appearance.ForeColor = ThemeManager.SecondaryText;
        _lastUpdated.Appearance.Options.UseForeColor = true;
        _refresh.Location = new Point(0, 0);
        _refresh.Dock = DockStyle.Right;
        ThemeManager.ApplyPrimaryButton(_refresh);
        header.Controls.Add(_lastUpdated);
        header.Controls.Add(_refresh);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = ThemeManager.Canvas };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 102));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        content.Controls.Add(header, 0, 0);
        content.Controls.Add(_cards, 0, 1);
        content.Controls.Add(charts, 0, 2);
        content.Controls.Add(lists, 0, 3);
        root.Controls.Add(content, 0, 0);
        Controls.Add(root);
    }

    public async Task OnNavigatedToAsync(CancellationToken ct)
    {
        if (_loading || IsDisposed) return;
        _loading = true;
        _refresh.Enabled = false;
        _lastUpdated.Text = UiText.Get("Common.Loading");
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<DashboardService>();
            var data = await service.GetAsync(linked.Token);
            if (IsDisposed || linked.IsCancellationRequested) return;
            _showConnectionState(true);
            Render(data);
            _lastUpdated.Text = UiText.Format("Dashboard.Updated", UiText.SalonTime(DateTimeOffset.UtcNow));
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested) { }
        catch (Exception exception)
        {
            if (IsDisposed) return;
            _showConnectionState(false);
            UiErrorPresenter.Show(this, exception);
        }
        finally
        {
            _loading = false;
            if (!IsDisposed) _refresh.Enabled = true;
        }
    }

    private void Render(DashboardDto data)
    {
        _values[0].Text = data.ActiveMemberCount.ToString("N0");
        _values[1].Text = data.ExpiringCount.ToString("N0");
        _values[2].Text = data.MonthlyCollections.ToString("N2") + " ₺";
        _values[3].Text = data.TodayVisits.ToString("N0");
        _revenueChart.Series.Clear();
        var revenue = new Series(UiText.Get("Dashboard.RevenueTitle"), ViewType.Bar);
        foreach (var item in data.MonthlySeries)
            revenue.Points.Add(new SeriesPoint(item.MonthStart.ToString("MMM yy"), item.Amount));
        revenue.ArgumentScaleType = ScaleType.Qualitative;
        revenue.LabelsVisibility = DefaultBoolean.False;
        _revenueChart.Series.Add(revenue);
        _revenueChart.Legend.Visibility = DefaultBoolean.False;
        if (_revenueChart.Diagram is XYDiagram diagram)
        {
            diagram.DefaultPane.BackColor = ThemeManager.Surface;
            diagram.DefaultPane.FillStyle.FillMode = FillMode.Solid;
            diagram.AxisX.Label.TextColor = ThemeManager.SecondaryText;
            diagram.AxisY.Label.TextColor = ThemeManager.SecondaryText;
        }
        if (revenue.View is SideBySideBarSeriesView bars)
        {
            bars.Color = ThemeManager.Accent;
            bars.FillStyle.FillMode = FillMode.Solid;
        }
        _statusChart.Series.Clear();
        var statuses = new Series(UiText.Get("Dashboard.StatusTitle"), ViewType.Doughnut);
        foreach (var status in data.MembershipStatuses.Where(status => status.Count > 0))
        {
            var point = new SeriesPoint(UiText.Get($"Dashboard.Status.{status.Status}"), status.Count)
            {
                Color = status.Status switch
                {
                    "Active" => ThemeManager.Accent,
                    "Cancelled" => ThemeManager.Error,
                    "Upcoming" => ColorTranslator.FromHtml("#6FA8DC"),
                    _ => ColorTranslator.FromHtml("#777777")
                }
            };
            statuses.Points.Add(point);
        }
        statuses.Label.TextPattern = "{A}: {V}";
        statuses.Label.TextColor = ThemeManager.Canvas;
        statuses.Label.BackColor = ThemeManager.PrimaryText;
        statuses.LabelsVisibility = DefaultBoolean.True;
        _statusChart.Series.Add(statuses);
        _statusChart.Legend.Visibility = DefaultBoolean.False;
        if (statuses.View is DoughnutSeriesView doughnut)
            doughnut.HoleRadiusPercent = 62;

        _expiringGrid.DataSource = data.ExpiringMemberships;
        _recentGrid.DataSource = data.RecentMemberships;
        SetMembershipCaptions(_expiringView);
        SetMembershipCaptions(_recentView);
    }

    private static void TranslateStatus(object? sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
    {
        if (e.Column.FieldName == "Status" && e.Value is string status)
            e.DisplayText = UiText.Get($"Dashboard.Status.{status}");
    }

    private static Control ChartPanel(string titleKey, Control body)
    {
        var panel = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(6), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(8) };
        panel.Appearance.BackColor = ThemeManager.Surface;
        panel.Appearance.Options.UseBackColor = true;
        var title = new LabelControl { Text = UiText.Get(titleKey), Dock = DockStyle.Top, Height = 30 };
        title.Appearance.ForeColor = ThemeManager.PrimaryText;
        title.Appearance.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        title.Appearance.Options.UseForeColor = true;
        title.Appearance.Options.UseFont = true;
        body.Dock = DockStyle.Fill;
        panel.Controls.Add(body);
        panel.Controls.Add(title);
        return panel;
    }

    private static void ConfigureGrid(GridControl control, GridView view)
    {
        control.MainView = view;
        ThemeManager.ApplyGrid(view);
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.CustomColumnDisplayText += TranslateStatus;
    }

    private static void SetMembershipCaptions(GridView view)
    {
        if (view.Columns.Count == 0) return;
        Set("MemberName", "Common.Member");
        Set("PlanName", "Membership.Plan");
        Set("LastValidDay", "Dashboard.LastDay");
        Set("Balance", "Membership.Balance");
        Set("Status", "Common.Status");
        foreach (var name in new[] { "Id", "MemberId", "PlanId", "StartDate", "EndDateExclusive", "AgreedPrice" })
            if (view.Columns[name] is { } column) column.Visible = false;

        void Set(string field, string resource)
        {
            if (view.Columns[field] is { } column)
            {
                column.Caption = UiText.Get(resource);
                if (field is "LastValidDay") column.DisplayFormat.FormatString = "dd.MM.yyyy";
                if (field is "Balance")
                {
                    column.DisplayFormat.FormatType = FormatType.Numeric;
                    column.DisplayFormat.FormatString = "n2";
                }
            }
        }
    }
}
