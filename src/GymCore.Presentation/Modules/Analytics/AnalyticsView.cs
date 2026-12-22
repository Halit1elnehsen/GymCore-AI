using DevExpress.XtraEditors;
using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Analytics;

public sealed class AnalyticsView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DateEdit _from = new();
    private readonly DateEdit _to = new();
    private readonly SimpleButton _analyze = new() { Text = UiText.Get("Analytics.Analyze"), Size = new Size(210, 38) };
    private readonly SimpleButton _cancel = new() { Text = UiText.Get("Common.Cancel"), Size = new Size(88, 38), Enabled = false };
    private readonly LabelControl _preview = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };
    private readonly MemoEdit _output = new() { Dock = DockStyle.Fill, TabIndex = 1 };
    private readonly LabelControl _status = new() { Dock = DockStyle.Fill };
    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _request;
    private bool _datesInitialized;
    private bool _analyzeAfterCurrentRequest;

    public AnalyticsView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = ThemeManager.Canvas, Padding = new Padding(8)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, TabIndex = 0 };
        AddDateField(toolbar, _from, "Analytics.From", 0);
        AddDateField(toolbar, _to, "Analytics.To", 1);
        _analyze.TabIndex = 2;
        _cancel.TabIndex = 3;
        ThemeManager.ApplyPrimaryButton(_analyze);
        toolbar.Controls.AddRange([_analyze, _cancel]);

        _preview.Appearance.BackColor = ThemeManager.Surface;
        _preview.Appearance.ForeColor = ThemeManager.PrimaryText;
        _preview.Appearance.Font = new Font("Segoe UI", 10F);
        _output.Properties.ReadOnly = true;
        _output.Properties.ScrollBars = ScrollBars.Vertical;
        _output.Properties.Appearance.BackColor = ThemeManager.Surface;
        _output.Properties.Appearance.ForeColor = ThemeManager.PrimaryText;
        _output.Properties.Appearance.Font = new Font("Segoe UI", 10F);
        _output.AccessibleName = UiText.Get("Nav.Analytics");

        _analyze.Click += async (_, _) => await LoadAnalysisAsync(true, CancellationToken.None);
        _cancel.Click += (_, _) => _request?.Cancel();
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_status, 0, 1);
        root.Controls.Add(_preview, 0, 2);
        root.Controls.Add(_output, 0, 3);
        Controls.Add(root);
    }

    private void AddDateField(Control toolbar, DateEdit editor, string key, int index)
    {
        var field = new FlowLayoutPanel { AutoSize = true, WrapContents = false, TabIndex = index };
        var label = new LabelControl { Text = UiText.Get(key), Margin = new Padding(0, 10, 8, 0), TabStop = false };
        editor.AccessibleName = label.Text;
        editor.Width = 142;
        editor.Margin = new Padding(0, 8, 12, 0);
        editor.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        editor.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        editor.EditValueChanged += (_, _) =>
        {
            if (_request is not null || IsDisposed) return;
            _preview.Text = _output.Text = string.Empty;
            SetStatus("Analytics.Changed");
        };
        field.Controls.AddRange([label, editor]);
        toolbar.Controls.Add(field);
    }

    public Task OnNavigatedToAsync(CancellationToken ct) => LoadAnalysisAsync(false, ct);

    public Task RunAnalysisAsync()
    {
        if (_request is not null)
        {
            _analyzeAfterCurrentRequest = true;
            return Task.CompletedTask;
        }
        return LoadAnalysisAsync(true, CancellationToken.None);
    }

    private async Task LoadAnalysisAsync(bool analyze, CancellationToken ct)
    {
        if (_request is not null || IsDisposed) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        _request = request;
        _from.Enabled = _to.Enabled = _analyze.Enabled = false;
        _cancel.Enabled = analyze;
        if (analyze) _cancel.Focus();
        _preview.Text = _output.Text = string.Empty;
        SetStatus("Common.Loading");
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            if (!_datesInitialized)
            {
                var today = scope.ServiceProvider.GetRequiredService<IClock>().Today;
                _from.DateTime = today.AddDays(-29).ToDateTime(TimeOnly.MinValue);
                _to.DateTime = today.ToDateTime(TimeOnly.MinValue);
                _datesInitialized = true;
            }
            if (_from.EditValue is not DateTime start || _to.EditValue is not DateTime end)
            {
                SetStatus("Analytics.Date", ThemeManager.Error);
                return;
            }

            var from = DateOnly.FromDateTime(start);
            var to = DateOnly.FromDateTime(end);
            var service = scope.ServiceProvider.GetRequiredService<BusinessAnalysisService>();
            if (!analyze)
            {
                var metrics = await service.GetMetricsAsync(from, to, request.Token);
                request.Token.ThrowIfCancellationRequested();
                RenderMetrics(metrics);
                SetStatus("Analytics.Ready");
                return;
            }

            var result = await service.AnalyzeAsync(from, to, metrics =>
            {
                RenderMetrics(metrics);
                SetStatus("Analytics.Pending", ThemeManager.Accent);
            }, request.Token);
            request.Token.ThrowIfCancellationRequested();
            _output.Text = UiText.Format("Analytics.Result", result.Summary, Bullets(result.Findings),
                Bullets(result.Recommendations), result.Limitations);
            SetStatus("Analytics.Success", ThemeManager.Success);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            if (!IsDisposed) SetStatus("Analytics.Cancelled");
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
                SetStatus(exception switch
                {
                    EmptyAnalysisException => "Analytics.Empty",
                    ArgumentOutOfRangeException => "Analytics.Range",
                    TimeoutException => "Analytics.Timeout",
                    AnalysisProviderException { Kind: AnalysisErrorKind.RateLimit } => "Analytics.Limit",
                    AnalysisProviderException { Kind: AnalysisErrorKind.Authentication } => "Analytics.Auth",
                    AnalysisProviderException { Kind: AnalysisErrorKind.ServiceUnavailable } => "Analytics.Busy",
                    _ => "Analytics.Error"
                }, ThemeManager.Error);
        }
        finally
        {
            _request = null;
            var runQueuedAnalysis = _analyzeAfterCurrentRequest;
            _analyzeAfterCurrentRequest = false;
            if (!IsDisposed)
            {
                _from.Enabled = _to.Enabled = _analyze.Enabled = true;
                if (_cancel.Focused) _analyze.Focus();
                _cancel.Enabled = false;
            }
            if (runQueuedAnalysis && !IsDisposed)
                await LoadAnalysisAsync(true, _lifetime.Token);
        }
    }

    private static string Bullets(IEnumerable<string> lines) =>
        string.Join(Environment.NewLine, lines.Select(line => "• " + line));

    private void SetStatus(string key, Color? color = null)
    {
        _status.Text = UiText.Get(key);
        _status.Appearance.ForeColor = color ?? ThemeManager.SecondaryText;
    }

    private void RenderMetrics(AnalysisMetrics m) => _preview.Text =
        UiText.Format("Analytics.Today", m.ActiveMemberCountToday, m.ExpiringNext7Days, m.OutstandingBalanceTodayTry) +
        Environment.NewLine + UiText.Format("Analytics.Period", m.NewMembershipsInRange, m.VisitsInRange, m.CollectionsInRangeTry);

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }
}
