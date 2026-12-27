using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Memberships;

public sealed class MembershipView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly ComboBoxEdit _status = new();
    private readonly SimpleButton _sell = Button(UiText.Get("Membership.NewSale"));
    private readonly SimpleButton _renew = Button(UiText.Get("Membership.Renew"));
    private readonly SimpleButton _cancel = Button(UiText.Get("Membership.CancelAction"));
    private readonly SimpleButton _refresh = Button(UiText.Get("Common.RefreshList"));
    private bool _loading;
    private bool _busy;

    public MembershipView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        Disposed += (_, _) => _lifetime.Cancel();
        BuildLayout();
        _status.SelectedIndexChanged += async (_, _) => await LoadAsync();
        _sell.Click += async (_, _) => await SellAsync(null, null);
        _renew.Click += async (_, _) => await RenewAsync();
        _cancel.Click += async (_, _) => await CancelAsync();
        _refresh.Click += async (_, _) => await LoadAsync();
        _gridView.FocusedRowChanged += (_, _) => UpdateCommands();
    }

    public Task OnNavigatedToAsync(CancellationToken ct) =>
        _busy || IsDisposed ? Task.CompletedTask : LoadAsync(ct);

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, BackColor = ThemeManager.Canvas };
        _grid.AccessibleName = UiText.Get("Nav.Memberships");
        _status.AccessibleName = UiText.Get("Common.Status");
        _renew.Width = 136;
        _refresh.Width = 120;
        _status.Width = 155;
        _status.Properties.Items.AddRange(new object[] { UiText.Get("Common.FilterAll"), UiText.Get("Common.FilterActive"), UiText.Get("Membership.FilterUpcoming"), UiText.Get("Membership.FilterExpired"), UiText.Get("Membership.FilterCancelled") });
        _status.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[] { _sell, _renew, _cancel, _refresh, _status });
        _grid.MainView = _gridView;
        _grid.Dock = DockStyle.Fill;
        ThemeManager.ApplyToolbar(toolbar, _grid);
        ThemeManager.ApplyGrid(_gridView);
        ThemeManager.ApplyPrimaryButton(_sell);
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

    private async Task LoadAsync(CancellationToken ct = default)
    {
        if (_loading || IsDisposed || ct.IsCancellationRequested) return;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        _loading = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var all = await service.ListAsync(null, linked.Token);
            linked.Token.ThrowIfCancellationRequested();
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
            if (!IsDisposed) UpdateCommands();
        }
    }

    public Task OpenSaleAsync(long memberId) => SellAsync(memberId, null);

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
            if (members.Length == 0 || plans.Length == 0 ||
                (memberId.HasValue && !members.Any(m => m.Id == memberId)))
            {
                XtraMessageBox.Show(this, "Satış için aktif üye ve aktif paket gerekir.", "Üyelik");
                return;
            }
            if (memberId.HasValue && !startDate.HasValue)
                startDate = await services.GetRequiredService<MembershipService>()
                    .GetRenewalSuggestionAsync(memberId.Value, _lifetime.Token);
            if (IsDisposed || !Visible) return;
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
        if (_gridView.Columns[nameof(MembershipDto.EndDateExclusive)] is { } exclusiveEnd) exclusiveEnd.Visible = false;
        FormatColumn(nameof(MembershipDto.StartDate), "Membership.Start", DevExpress.Utils.FormatType.DateTime, "d", 86);
        FormatColumn(nameof(MembershipDto.LastValidDay), "Membership.LastValidDay", DevExpress.Utils.FormatType.DateTime, "d", 86);
        FormatColumn(nameof(MembershipDto.AgreedPrice), "Membership.AgreedPrice", DevExpress.Utils.FormatType.Numeric, "n2", 90);
        FormatColumn(nameof(MembershipDto.Balance), "Membership.Balance", DevExpress.Utils.FormatType.Numeric, "n2", 80);
        if (_gridView.Columns[nameof(MembershipDto.Status)] is { } status)
        {
            status.Caption = UiText.Get("Common.Status");
            status.MinWidth = LogicalToDeviceUnits(86);
        }
        _gridView.BestFitColumns();

        void FormatColumn(string field, string caption, DevExpress.Utils.FormatType type, string format, int width)
        {
            if (_gridView.Columns[field] is not { } column) return;
            column.Caption = UiText.Get(caption);
            column.MinWidth = LogicalToDeviceUnits(width);
            column.DisplayFormat.FormatType = type;
            column.DisplayFormat.FormatString = format;
        }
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
        if (memberId.HasValue) { _member.EditValue = memberId.Value; _member.Enabled = false; }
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
        _summary.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _summary.Appearance.Options.UseTextOptions = true;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.Controls.Add(_summary, 0, 3);
        layout.SetColumnSpan(_summary, 2);
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            TabIndex = 4,
            Margin = Padding.Empty
        };
        var save = new SimpleButton { Text = UiText.Get("Membership.SaveSale"), DialogResult = DialogResult.OK, Width = 130, Height = 30, TabIndex = 0 };
        var cancel = new SimpleButton { Text = UiText.Get("Common.Cancel"), DialogResult = DialogResult.Cancel, Width = 100, Height = 30, TabIndex = 1 };
        ThemeManager.ApplyPrimaryButton(save);
        save.Click += (_, _) =>
        {
            if (_member.EditValue is not null && _plan.EditValue is not null && _start.EditValue is DateTime date)
                Input = new MembershipSaleInput(Convert.ToInt64(_member.EditValue), Convert.ToInt64(_plan.EditValue), DateOnly.FromDateTime(date));
            else
            {
                DialogResult = DialogResult.None;
                XtraMessageBox.Show(this, "Üye, paket ve başlangıç tarihi seçin.", Text);
            }
        };
        buttons.Controls.AddRange(new Control[] { cancel, save });
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
        ActiveControl = _member;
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
        layout.Controls.Add(new LabelControl { Text = label, Anchor = AnchorStyles.Left, TabStop = false }, 0, row);
        editor.TabIndex = row;
        editor.AccessibleName = label;
        editor.Dock = DockStyle.Fill;
        layout.Controls.Add(editor, 1, row);
    }
}
