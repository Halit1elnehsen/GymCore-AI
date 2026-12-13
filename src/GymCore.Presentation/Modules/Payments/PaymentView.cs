using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Domain.Payments;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Payments;

public sealed class PaymentView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly LookUpEdit _membership = new();
    private readonly SpinEdit _amount = new();
    private readonly ComboBoxEdit _method = new();
    private readonly LabelControl _summary = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 42, Padding = new Padding(8, 0, 8, 4) };
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly SimpleButton _record = new() { Text = UiText.Get("Payment.Record"), Width = 120, Height = 30 };
    private readonly SimpleButton _refresh = new() { Text = UiText.Get("Common.Refresh"), Width = 90, Height = 30 };
    private bool _loading;
    private bool _busy;

    public PaymentView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        Disposed += (_, _) => _lifetime.Cancel();
        BuildLayout();
        _membership.EditValueChanged += async (_, _) => await LoadSelectedAsync();
        _record.Click += async (_, _) => await RecordAsync();
        _refresh.Click += async (_, _) => await LoadAsync(Selected()?.Id);
    }

    public Task OnNavigatedToAsync(CancellationToken ct) =>
        _busy || IsDisposed ? Task.CompletedTask : LoadAsync(Selected()?.Id, ct);

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, BackColor = ThemeManager.Canvas };
        _grid.AccessibleName = UiText.Get("Nav.Payments");
        _membership.AccessibleName = UiText.Get("Payment.Membership");
        _amount.AccessibleName = UiText.Get("Payment.Amount");
        _method.AccessibleName = UiText.Get("Payment.Method");

        _membership.Width = 345;
        _membership.Properties.PopupWidth = 480;
        _membership.Properties.NullText = UiText.Get("Payment.ChooseMembership");
        _membership.Properties.ShowHeader = false;
        _membership.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(PaymentMembershipOption.DisplayName), UiText.Get("Payment.Membership")));
        _amount.Width = 150;
        _amount.Properties.MinValue = 0.01m;
        _amount.Properties.MaxValue = 9_999_999_999.99m;
        _amount.Properties.Increment = 0.01m;
        _amount.Properties.EditMask = "n2";
        _amount.Properties.DisplayFormat.FormatString = "n2";
        _amount.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _amount.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
        _method.Width = 145;
        _method.Properties.Items.AddRange(new object[] { UiText.Get("Payment.Cash"), UiText.Get("Payment.Card"), UiText.Get("Payment.BankTransfer") });
        _method.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[]
        {
            _membership,
            _amount,
            _method,
            _record,
            _refresh
        });

        _grid.MainView = _gridView;
        _grid.Dock = DockStyle.Fill;
        ThemeManager.ApplyToolbar(toolbar, _grid);
        ThemeManager.ApplyGrid(_gridView);
        ThemeManager.ApplyPrimaryButton(_record);
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName != nameof(PaymentDto.Method)) return;
            e.DisplayText = e.Value is PaymentMethod method ? MethodLabel(method) : e.DisplayText;
        };

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(toolbar);
        UpdateCommands();
    }

    private async Task LoadAsync(long? selectedId, CancellationToken ct = default)
    {
        if (_loading || IsDisposed || ct.IsCancellationRequested) return;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _lifetime.Token);
        _loading = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var options = (await service.ListAsync(null, linked.Token))
                .Where(item => item.Status != "Cancelled")
                .Select(item => new PaymentMembershipOption(
                    item.Id,
                    $"#{item.Id} · {item.MemberName} · {item.PlanName} · {UiText.Get("Payment.Remaining")} {item.Balance:n2} ₺",
                    item.AgreedPrice,
                    item.Balance))
                .ToArray();

            linked.Token.ThrowIfCancellationRequested();
            _membership.Properties.DataSource = options;
            _membership.Properties.ValueMember = nameof(PaymentMembershipOption.Id);
            _membership.Properties.DisplayMember = nameof(PaymentMembershipOption.DisplayName);
            var selected = options.FirstOrDefault(item => item.Id == selectedId) ?? options.FirstOrDefault();
            _membership.EditValue = selected?.Id;
            if (selected is null)
            {
                UpdateSummary(null);
                _grid.DataSource = Array.Empty<PaymentDto>();
            }
            else
            {
                UpdateSummary(selected);
                var history = await scope.ServiceProvider.GetRequiredService<PaymentService>()
                    .ListAsync(selected.Id, linked.Token);
                linked.Token.ThrowIfCancellationRequested();
                _grid.DataSource = history;
            }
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

    private async Task LoadSelectedAsync()
    {
        if (_loading) return;
        var selected = Selected();
        UpdateSummary(selected);
        if (selected is null)
        {
            _grid.DataSource = Array.Empty<PaymentDto>();
            UpdateCommands();
            return;
        }

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var history = await scope.ServiceProvider.GetRequiredService<PaymentService>()
                .ListAsync(selected.Id, _lifetime.Token);
            if (IsDisposed || Selected()?.Id != selected.Id) return;
            _grid.DataSource = history;
            SetCaptions();
        }
        catch (Exception exception)
        {
            UiErrorPresenter.Show(this, exception);
        }
        UpdateCommands();
    }

    private async Task RecordAsync()
    {
        if (_busy || _loading || IsDisposed) return;
        var selected = Selected();
        if (selected is null || _method.SelectedIndex is < 0 or > 2) return;
        var amount = _amount.Value;
        if (amount <= 0 || amount > selected.Balance)
        {
            XtraMessageBox.Show(this, UiText.Get("Payment.AmountInvalid"), UiText.Get("App.Name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var method = SelectedMethod();
        _busy = true;
        UpdateCommands();
        try
        {
            if (XtraMessageBox.Show(
                    this,
                    UiText.Format("Payment.ConfirmRecord", amount, MethodLabel(method)),
                    UiText.Get("Payment.ConfirmTitle"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<PaymentService>()
                .RecordPaymentAsync(selected.Id, amount, method, _lifetime.Token);
            await LoadAsync(selected.Id);
        }
        catch (Exception exception)
        {
            UiErrorPresenter.Show(this, exception);
        }
        finally
        {
            _busy = false;
            UpdateCommands();
        }
    }

    private PaymentMembershipOption? Selected() => _membership.GetSelectedDataRow() as PaymentMembershipOption;

    private void UpdateSummary(PaymentMembershipOption? selected)
    {
        if (selected is null)
        {
            _summary.Text = UiText.Get("Payment.SelectMembershipHint");
            _amount.Properties.MaxValue = 9_999_999_999.99m;
            return;
        }

        var paid = selected.AgreedPrice - selected.Balance;
        _summary.Text = UiText.Format("Payment.BalanceSummary", selected.AgreedPrice, paid, selected.Balance);
        _amount.Properties.MaxValue = Math.Max(0.01m, selected.Balance);
        if (_amount.Value > selected.Balance || _amount.Value <= 0)
            _amount.Value = selected.Balance > 0 ? selected.Balance : 0.01m;
    }

    private void SetCaptions()
    {
        if (_gridView.Columns[nameof(PaymentDto.Id)] is { } id) id.Caption = UiText.Get("Payment.Number");
        if (_gridView.Columns[nameof(PaymentDto.MembershipId)] is { } membershipId) membershipId.Visible = false;
        if (_gridView.Columns[nameof(PaymentDto.Amount)] is { } amount)
        {
            amount.Caption = UiText.Get("Payment.Amount");
            amount.MinWidth = LogicalToDeviceUnits(115);
            amount.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            amount.DisplayFormat.FormatString = "n2";
        }
        if (_gridView.Columns[nameof(PaymentDto.Method)] is { } method) method.Caption = UiText.Get("Payment.Method");
        if (_gridView.Columns[nameof(PaymentDto.PaidAt)] is { } paidAt)
        {
            paidAt.Caption = UiText.Get("Payment.PaidAt");
            paidAt.MinWidth = LogicalToDeviceUnits(126);
            paidAt.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            paidAt.DisplayFormat.FormatString = "g";
        }
        _gridView.BestFitColumns();
    }

    private void UpdateCommands()
    {
        var selected = Selected();
        var enabled = !_loading && !_busy;
        _membership.Enabled = enabled;
        _amount.Enabled = enabled && selected?.Balance > 0;
        _method.Enabled = enabled && selected?.Balance > 0;
        _record.Enabled = enabled && selected?.Balance > 0;
        _refresh.Enabled = enabled;
    }

    private PaymentMethod SelectedMethod() => _method.SelectedIndex switch
    {
        0 => PaymentMethod.Cash,
        1 => PaymentMethod.Card,
        2 => PaymentMethod.BankTransfer,
        _ => throw new InvalidOperationException(UiText.Get("Payment.MethodMissing"))
    };

    private static string MethodLabel(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => UiText.Get("Payment.Cash"),
        PaymentMethod.Card => UiText.Get("Payment.Card"),
        PaymentMethod.BankTransfer => UiText.Get("Payment.BankTransfer"),
        _ => UiText.Get("Payment.UnknownMethod")
    };
}

internal sealed record PaymentMembershipOption(long Id, string DisplayName, decimal AgreedPrice, decimal Balance);
