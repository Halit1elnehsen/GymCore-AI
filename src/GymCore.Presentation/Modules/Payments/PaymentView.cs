using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Domain.Payments;
using GymCore.Presentation.Common;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Payments;

public sealed class PaymentView : XtraUserControl
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly LookUpEdit _membership = new();
    private readonly SpinEdit _amount = new();
    private readonly ComboBoxEdit _method = new();
    private readonly LabelControl _summary = new() { Dock = DockStyle.Top, Height = 34, Padding = new Padding(8, 8, 0, 0) };
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly SimpleButton _record = new() { Text = "Ödeme kaydet", Width = 120, Height = 30 };
    private readonly SimpleButton _refresh = new() { Text = "Yenile", Width = 90, Height = 30 };
    private bool _loading;
    private bool _busy;

    public PaymentView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        BuildLayout();
        Load += async (_, _) => await LoadAsync(null);
        _membership.EditValueChanged += async (_, _) => await LoadSelectedAsync();
        _record.Click += async (_, _) => await RecordAsync();
        _refresh.Click += async (_, _) => await LoadAsync(Selected()?.Id);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8),
            WrapContents = false
        };

        _membership.Width = 300;
        _membership.Properties.NullText = "Üyelik seçin";
        _membership.Properties.ShowHeader = false;
        _membership.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(PaymentMembershipOption.DisplayName), "Üyelik"));
        _amount.Width = 115;
        _amount.Properties.MinValue = 0.01m;
        _amount.Properties.MaxValue = 9_999_999_999.99m;
        _amount.Properties.Increment = 0.01m;
        _amount.Properties.EditMask = "n2";
        _amount.Properties.DisplayFormat.FormatString = "n2";
        _amount.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _amount.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
        _method.Width = 135;
        _method.Properties.Items.AddRange(new object[] { "Nakit", "Kart", "Banka transferi" });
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
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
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

    private async Task LoadAsync(long? selectedId)
    {
        if (_loading) return;
        _loading = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var options = (await service.ListAsync(null, CancellationToken.None))
                .Where(item => item.Status != "Cancelled")
                .Select(item => new PaymentMembershipOption(
                    item.Id,
                    $"#{item.Id} · {item.MemberName} · {item.PlanName} · Kalan {item.Balance:n2} ₺",
                    item.AgreedPrice,
                    item.Balance))
                .ToArray();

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
                _grid.DataSource = await scope.ServiceProvider.GetRequiredService<PaymentService>()
                    .ListAsync(selected.Id, CancellationToken.None);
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
            UpdateCommands();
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
            _grid.DataSource = await scope.ServiceProvider.GetRequiredService<PaymentService>()
                .ListAsync(selected.Id, CancellationToken.None);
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
        var selected = Selected();
        if (selected is null || _method.SelectedIndex is < 0 or > 2) return;
        var amount = _amount.Value;
        if (amount <= 0 || amount > selected.Balance)
        {
            XtraMessageBox.Show(this, "Ödeme tutarı sıfırdan büyük ve kalan bakiyeden fazla olmamalıdır.", "GymCore AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (XtraMessageBox.Show(
                this,
                $"{amount:n2} ₺ tutarında {MethodLabel(SelectedMethod())} ödemesi kaydedilsin mi?",
                "Ödeme onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _busy = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<PaymentService>()
                .RecordPaymentAsync(selected.Id, amount, SelectedMethod(), CancellationToken.None);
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
            _summary.Text = "Ödeme geçmişini görmek veya kayıt oluşturmak için üyelik seçin.";
            _amount.Properties.MaxValue = 9_999_999_999.99m;
            return;
        }

        var paid = selected.AgreedPrice - selected.Balance;
        _summary.Text = $"Anlaşılan: {selected.AgreedPrice:n2} ₺     Ödenen: {paid:n2} ₺     Kalan: {selected.Balance:n2} ₺";
        _amount.Properties.MaxValue = Math.Max(0.01m, selected.Balance);
        if (_amount.Value > selected.Balance || _amount.Value <= 0)
            _amount.Value = selected.Balance > 0 ? selected.Balance : 0.01m;
    }

    private void SetCaptions()
    {
        if (_gridView.Columns[nameof(PaymentDto.Id)] is { } id) id.Caption = "Ödeme No";
        if (_gridView.Columns[nameof(PaymentDto.MembershipId)] is { } membershipId) membershipId.Visible = false;
        if (_gridView.Columns[nameof(PaymentDto.Amount)] is { } amount)
        {
            amount.Caption = "Tutar (₺)";
            amount.DisplayFormat.FormatString = "n2";
        }
        if (_gridView.Columns[nameof(PaymentDto.Method)] is { } method) method.Caption = "Yöntem";
        if (_gridView.Columns[nameof(PaymentDto.PaidAt)] is { } paidAt)
        {
            paidAt.Caption = "Ödeme zamanı";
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
        _ => throw new InvalidOperationException("Ödeme yöntemi seçilmedi.")
    };

    private static string MethodLabel(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Nakit",
        PaymentMethod.Card => "Kart",
        PaymentMethod.BankTransfer => "Banka transferi",
        _ => "Bilinmiyor"
    };
}

internal sealed record PaymentMembershipOption(long Id, string DisplayName, decimal AgreedPrice, decimal Balance);
