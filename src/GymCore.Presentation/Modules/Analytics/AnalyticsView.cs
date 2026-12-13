using DevExpress.XtraEditors;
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
    private readonly SimpleButton _analyze = new();
    private readonly SimpleButton _cancel = new();
    private readonly LabelControl _preview = new();
    private readonly MemoEdit _output = new();
    private readonly LabelControl _status = new();
    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _request;
    private bool _loading;

    public AnalyticsView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        BackColor = ThemeManager.Canvas;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = ThemeManager.Canvas, Padding = new Padding(16) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var dateRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = ThemeManager.Canvas, Padding = new Padding(0, 8, 0, 0) };
        _from.Width = 160; _to.Width = 160;
        _from.Properties.DisplayFormat.FormatString = "dd.MM.yyyy"; _from.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        _to.Properties.DisplayFormat.FormatString = "dd.MM.yyyy"; _to.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        dateRow.Controls.AddRange([new LabelControl { Text = "Başlangıç", Padding = new Padding(0, 8, 0, 0), AutoSizeMode = LabelAutoSizeMode.None, Width = 78 }, _from,
            new LabelControl { Text = "Bitiş", Padding = new Padding(16, 8, 0, 0), AutoSizeMode = LabelAutoSizeMode.None, Width = 64 }, _to]);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = ThemeManager.Canvas };
        _analyze.Text = "İşletme analizini çalıştır"; _analyze.Width = 210; _analyze.Height = 40; ThemeManager.ApplyPrimaryButton(_analyze);
        _cancel.Text = "İptal"; _cancel.Width = 90; _cancel.Height = 40; _cancel.Enabled = false;
        actions.Controls.AddRange([_analyze, _cancel]);
        _preview.Dock = DockStyle.Fill; _preview.Padding = new Padding(12); _preview.Appearance.BackColor = ThemeManager.Surface;
        _preview.Appearance.ForeColor = ThemeManager.PrimaryText; _preview.Appearance.Font = new Font("Segoe UI", 9.5F);
        _preview.Appearance.Options.UseBackColor = true; _preview.Appearance.Options.UseForeColor = true; _preview.Appearance.Options.UseFont = true;
        _status.Dock = DockStyle.Fill; _status.Appearance.ForeColor = ThemeManager.SecondaryText; _status.Appearance.Options.UseForeColor = true;
        _output.Dock = DockStyle.Fill; _output.Properties.ReadOnly = true; _output.Properties.ScrollBars = ScrollBars.Vertical;
        _output.Properties.Appearance.BackColor = ThemeManager.Surface; _output.Properties.Appearance.ForeColor = ThemeManager.PrimaryText;
        _output.Properties.Appearance.Options.UseBackColor = true; _output.Properties.Appearance.Options.UseForeColor = true;
        _analyze.Click += async (_, _) => await AnalyzeAsync();
        _cancel.Click += (_, _) => _request?.Cancel();
        root.Controls.Add(dateRow, 0, 0); root.Controls.Add(actions, 0, 1); root.Controls.Add(_status, 0, 2);
        root.Controls.Add(_preview, 0, 3); root.Controls.Add(_output, 0, 4);
        Controls.Add(root);
    }

    public async Task OnNavigatedToAsync(CancellationToken ct)
    {
        if (_loading || IsDisposed) return;
        var today = DateOnly.FromDateTime(DateTime.Today);
        _to.DateTime = today.ToDateTime(TimeOnly.MinValue);
        _from.DateTime = today.AddDays(-29).ToDateTime(TimeOnly.MinValue);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<BusinessAnalysisService>();
            var metrics = await service.GetMetricsAsync(DateOnly.FromDateTime(_from.DateTime), today, linked.Token);
            RenderMetrics(metrics);
            _status.Text = "Ölçüler veritabanından yüklendi. Analiz yalnız bu toplulaştırılmış değerleri kullanır.";
        }
        catch (Exception exception) { _status.Text = SafeMessage(exception); }
    }

    private async Task AnalyzeAsync()
    {
        if (_loading || !DateOnly.TryParse(_from.Text, out var from) || !DateOnly.TryParse(_to.Text, out var to))
        { _status.Text = "Geçerli başlangıç ve bitiş tarihleri seçin."; return; }
        _loading = true; _analyze.Enabled = false; _cancel.Enabled = true; _output.Text = string.Empty;
        _request = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<BusinessAnalysisService>();
            var metrics = await service.GetMetricsAsync(from, to, _request.Token);
            RenderMetrics(metrics);
            var result = await service.AnalyzeAsync(from, to, _request.Token);
            _output.Text = $"ÖZET\r\n{result.Summary}\r\n\r\nBULGULAR\r\n{string.Join("\r\n", result.Findings.Select(x => "• " + x))}\r\n\r\nÖNERİLER\r\n{string.Join("\r\n", result.Recommendations.Select(x => "• " + x))}\r\n\r\nSINIRLILIKLAR\r\n{result.Limitations}";
            _status.Text = "Analiz tamamlandı.";
        }
        catch (OperationCanceledException) { _status.Text = "Analiz iptal edildi."; }
        catch (Exception exception) { _status.Text = SafeMessage(exception); }
        finally { _request.Dispose(); _request = null; _loading = false; if (!IsDisposed) { _analyze.Enabled = true; _cancel.Enabled = false; } }
    }

    private void RenderMetrics(AnalysisMetrics m) => _preview.Text =
        $"SEÇİLEN DÖNEMİN GERÇEK VERİLERİ\r\nAktif üye: {m.ActiveMemberCountToday:N0}   •   7 günde bitecek: {m.ExpiringNext7Days:N0}   •   Tahsilat: {m.CollectionsInRangeTry:N2} ₺\r\nZiyaret: {m.VisitsInRange:N0}   •   Yeni üyelik: {m.NewMembershipsInRange:N0}   •   Açık bakiye: {m.OutstandingBalanceTodayTry:N2} ₺";

    private static string SafeMessage(Exception exception) => exception switch
    {
        ArgumentOutOfRangeException => "Tarih aralığı 1 ile 365 gün arasında olmalıdır.",
        InvalidOperationException => exception.Message,
        TimeoutException => "Gemini yanıt vermedi. İnternet bağlantısını kontrol edip yeniden deneyin.",
        _ => "Analiz tamamlanamadı. Bağlantıyı veya API yapılandırmasını kontrol edin."
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _lifetime.Cancel(); _request?.Cancel(); _lifetime.Dispose(); }
        base.Dispose(disposing);
    }
}
