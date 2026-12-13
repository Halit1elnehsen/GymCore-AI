using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Memberships;

public sealed class MembershipView : XtraUserControl
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly ComboBoxEdit _status = new();
    private readonly SimpleButton _sell = Button(UiText.Get("Membership.NewSale"));
    private readonly SimpleButton _renew = Button(UiText.Get("Membership.Renew"));
    private readonly SimpleButton _cancel = Button(UiText.Get("Membership.CancelAction"));
    private readonly SimpleButton _refresh = Button(UiText.Get("Common.Refresh"));
    private bool _loading;
    private bool _busy;

    public MembershipView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        Disposed += (_, _) => _lifetime.Cancel();
        BuildLayout();
        Load += async (_, _) => await LoadAsync();
        _status.SelectedIndexChanged += async (_, _) => await LoadAsync();
        _sell.Click += async (_, _) => await SellAsync(null, null);
        _renew.Click += async (_, _) => await RenewAsync();
        _cancel.Click += async (_, _) => await CancelAsync();
        _refresh.Click += async (_, _) => await LoadAsync();
        _gridView.FocusedRowChanged += (_, _) => UpdateCommands();
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(16, 14, 12, 8), WrapContents = false, BackColor = ThemeManager.Canvas };
        _status.Width = 155;
        _status.Properties.Items.AddRange(new object[] { UiText.Get("Common.FilterAll"), UiText.Get("Common.FilterActive"), UiText.Get("Membership.FilterUpcoming"), UiText.Get("Membership.FilterExpired"), UiText.Get("Membership.FilterCancelled") });
        _status.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[] { _sell, _renew, _cancel, _refresh, _status });
        _grid.MainView = _gridView;
        _grid.Dock = DockStyle.Fill;
        _gridView.OptionsBehavior.Editable = false;
        ThemeManager.ApplyGrid(_gridView);
        ThemeManager.ApplyPrimaryButton(_sell);
        ThemeManager.ApplyPrimaryButton(_renew);
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName != nameof(MembershipDto.Status)) return;
            e.DisplayText = e.Value?.ToString() switch
            {
                "Active" => UiText.Get("Common.FilterActive"),
                "Upcoming" => UiText.Get("Membership.FilterUpcoming"),
                "Expired" => UiText.Get("Membership.FilterExpired"),
                "Cancelled" => UiText.Get("Membership.FilterCancelled"),
                _ => e.DisplayText
            };
        };
        Controls.Add(_grid);
        Controls.Add(toolbar);
        UpdateCommands();
    }

    private async Task LoadAsync()
    {
        if (_loading) return;
        _loading = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var all = await service.ListAsync(null, _lifetime.Token);
            var filtered = _status.SelectedIndex switch
            {
                1 => all.Where(item => item.Status == "Active"),
                2 => all.Where(item => item.Status == "Upcoming"),
                3 => all.Where(item => item.Status == "Expired"),
                4 => all.Where(item => item.Status == "Cancelled"),
                _ => all
            };
            _grid.DataSource = filtered.ToList();
            SetCaptions();
        }
        catch (Exception exception)
        {
            UiErrorPresenter.Show(this, exception);
        }
        finally
        {
            _loading = false;
            UpdateCommands();
        }
    }

    private async Task SellAsync(long? memberId, DateOnly? startDate)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var memberService = services.GetRequiredService<MemberService>();
            var planService = services.GetRequiredService<PlanService>();
            var clock = services.GetRequiredService<GymCore.Application.Abstractions.IClock>();
            var members = (await memberService.ListAsync(null, _lifetime.Token)).Where(item => item.IsActive).ToArray();
            var plans = (await planService.ListAsync(_lifetime.Token)).Where(item => item.IsActive).ToArray();
            using var dialog = new MembershipSaleDialog(members, plans, clock.Today, memberId, startDate);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;

            SetBusy(true);
            var service = services.GetRequiredService<MembershipService>();
            await service.SellAsync(dialog.Input.MemberId, dialog.Input.PlanId, dialog.Input.StartDate, _lifetime.Token);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            UiErrorPresenter.Show(this, exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RenewAsync()
    {
        var selected = SelectedMembership();
        if (selected is null) return;
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var suggestion = await service.GetRenewalSuggestionAsync(selected.MemberId, _lifetime.Token);
            await SellAsync(selected.MemberId, suggestion);
        }
        catch (Exception exception)
        {
            UiErrorPresenter.Show(this, exception);
        }
    }

    private async Task CancelAsync()
    {
        var selected = SelectedMembership();
        if (selected is null || selected.Status != "Upcoming" || selected.Balance != selected.AgreedPrice) return;
        if (XtraMessageBox.Show(this, UiText.Get("Membership.CancelConfirm"), UiText.Get("Common.Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        SetBusy(true);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            await service.CancelAsync(selected.Id, _lifetime.Token);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            UiErrorPresenter.Show(this, exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private MembershipDto? SelectedMembership() => _gridView.GetFocusedRow() as MembershipDto;

    private void SetCaptions()
    {
        if (_gridView.Columns[nameof(MembershipDto.Id)] is { } id) id.Caption = UiText.Get("Membership.Number");
        if (_gridView.Columns[nameof(MembershipDto.MemberId)] is { } memberId) memberId.Visible = false;
        if (_gridView.Columns[nameof(MembershipDto.PlanId)] is { } planId) planId.Visible = false;
        if (_gridView.Columns[nameof(MembershipDto.MemberName)] is { } member) member.Caption = UiText.Get("Common.Member");
        if (_gridView.Columns[nameof(MembershipDto.PlanName)] is { } plan) plan.Caption = UiText.Get("Membership.Plan");
        if (_gridView.Columns[nameof(MembershipDto.StartDate)] is { } start) start.Caption = UiText.Get("Membership.Start");
        if (_gridView.Columns[nameof(MembershipDto.EndDateExclusive)] is { } exclusiveEnd) exclusiveEnd.Visible = false;
        if (_gridView.Columns[nameof(MembershipDto.LastValidDay)] is { } end) { end.Caption = UiText.Get("Membership.LastValidDay"); end.DisplayFormat.FormatString = "d"; end.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime; }
        if (_gridView.Columns[nameof(MembershipDto.AgreedPrice)] is { } price) { price.Caption = UiText.Get("Membership.AgreedPrice"); price.DisplayFormat.FormatString = "n2"; }
        if (_gridView.Columns[nameof(MembershipDto.Balance)] is { } balance) { balance.Caption = UiText.Get("Membership.Balance"); balance.DisplayFormat.FormatString = "n2"; }
        if (_gridView.Columns[nameof(MembershipDto.Status)] is { } status) status.Caption = UiText.Get("Common.Status");
        _gridView.BestFitColumns();
    }

    private void UpdateCommands()
    {
        var selected = SelectedMembership();
        var enabled = !_loading && !_busy;
        _sell.Enabled = enabled;
        _renew.Enabled = enabled && selected is not null;
        _cancel.Enabled = enabled && selected?.Status == "Upcoming" && selected.Balance == selected.AgreedPrice;
        _refresh.Enabled = enabled;
        _status.Enabled = enabled;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateCommands();
    }

    private static SimpleButton Button(string text) => new() { Text = text, Width = 105, Height = 30, Margin = new Padding(2, 1, 2, 1) };
}

internal sealed record MembershipSaleInput(long MemberId, long PlanId, DateOnly StartDate);

internal sealed class MembershipSaleDialog : XtraForm
{
    private readonly LookUpEdit _member = new();
    private readonly LookUpEdit _plan = new();
    private readonly DateEdit _start = new();
    private readonly LabelControl _summary = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    public MembershipSaleDialog(MemberDto[] members, PlanDto[] plans, DateOnly today, long? memberId, DateOnly? startDate)
    {
        ThemeManager.ApplyForm(this);
        Text = UiText.Get("Membership.SaleTitle");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(500, 275);
        ConfigureLookup(_member, members, nameof(MemberDto.Id), nameof(MemberDto.FullName), UiText.Get("Membership.ChooseMember"));
        ConfigureLookup(_plan, plans, nameof(PlanDto.Id), nameof(PlanDto.Name), UiText.Get("Membership.ChoosePlan"));
        if (memberId.HasValue) _member.EditValue = memberId.Value;
        _start.Properties.MinValue = today.ToDateTime(TimeOnly.MinValue);
        _start.Properties.MaxValue = DateOnly.MaxValue.ToDateTime(TimeOnly.MinValue);
        _start.Properties.Mask.EditMask = "d";
        _start.EditValue = (startDate ?? today).ToDateTime(TimeOnly.MinValue);
        _member.EditValueChanged += (_, _) => UpdateSummary();
        _plan.EditValueChanged += (_, _) => UpdateSummary();
        _start.EditValueChanged += (_, _) => UpdateSummary();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(layout, 0, UiText.Get("Common.Member"), _member);
        AddField(layout, 1, UiText.Get("Membership.Plan"), _plan);
        AddField(layout, 2, UiText.Get("Membership.Start"), _start);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(_summary, 0, 3);
        layout.SetColumnSpan(_summary, 2);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new SimpleButton { Text = UiText.Get("Membership.SaveSale"), DialogResult = DialogResult.OK, Width = 110 };
        var cancel = new SimpleButton { Text = UiText.Get("Common.Cancel"), DialogResult = DialogResult.Cancel, Width = 90 };
        ThemeManager.ApplyPrimaryButton(save);
        save.Click += (_, _) =>
        {
            if (_member.EditValue is not null && _plan.EditValue is not null && _start.EditValue is DateTime date)
                Input = new MembershipSaleInput(Convert.ToInt64(_member.EditValue), Convert.ToInt64(_plan.EditValue), DateOnly.FromDateTime(date));
        };
        buttons.Controls.AddRange(new Control[] { cancel, save });
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
        UpdateSummary();
    }

    public MembershipSaleInput? Input { get; private set; }

    private void UpdateSummary()
    {
        var plan = _plan.GetSelectedDataRow() as PlanDto;
        if (plan is null || _start.EditValue is not DateTime date)
        {
            _summary.Text = UiText.Get("Membership.SummaryHint");
            return;
        }

        var endExclusive = DateOnly.FromDateTime(date).AddDays(plan.DurationDays);
        _summary.Text = UiText.Format("Membership.Summary", plan.DurationDays, endExclusive.AddDays(-1), plan.Price);
    }

    private static void ConfigureLookup<T>(LookUpEdit editor, T[] data, string valueMember, string displayMember, string prompt)
    {
        editor.Properties.DataSource = data;
        editor.Properties.ValueMember = valueMember;
        editor.Properties.DisplayMember = displayMember;
        editor.Properties.NullText = prompt;
        editor.Properties.ShowHeader = false;
        editor.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(displayMember));
        editor.Dock = DockStyle.Fill;
    }

    private static void AddField(TableLayoutPanel layout, int row, string label, Control editor)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(new LabelControl { Text = label, Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) }, 0, row);
        editor.Dock = DockStyle.Fill;
        layout.Controls.Add(editor, 1, row);
    }
}
