using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Memberships;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Plans;

public sealed class PlanView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly ComboBoxEdit _status = new();
    private readonly SimpleButton _add = Button(UiText.Get("Common.AddPlan"));
    private readonly SimpleButton _edit = Button(UiText.Get("Common.Edit"));
    private readonly SimpleButton _deactivate = Button(UiText.Get("Common.Deactivate"));
    private readonly SimpleButton _delete = Button(UiText.Get("Common.Delete"));
    private readonly SimpleButton _refresh = Button(UiText.Get("Common.Refresh"));
    private bool _loading;
    private bool _busy;

    public PlanView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        Disposed += (_, _) => _lifetime.Cancel();
        BuildLayout();
        _status.SelectedIndexChanged += async (_, _) => await LoadAsync();
        _add.Click += async (_, _) => await AddPlanAsync();
        _edit.Click += async (_, _) => await EditPlanAsync();
        _deactivate.Click += async (_, _) => await DeactivatePlanAsync();
        _delete.Click += async (_, _) => await DeletePlanAsync();
        _refresh.Click += async (_, _) => await LoadAsync();
        _gridView.FocusedRowChanged += (_, _) => UpdateCommands();
    }

    public Task OnNavigatedToAsync(CancellationToken ct) =>
        _busy || IsDisposed ? Task.CompletedTask : LoadAsync(ct);

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, BackColor = ThemeManager.Canvas };
        _grid.AccessibleName = UiText.Get("Nav.Plans");
        _status.AccessibleName = UiText.Get("Common.Status");
        _status.Width = 120;
        _status.Properties.Items.AddRange(new object[] { UiText.Get("Common.FilterAll"), UiText.Get("Common.FilterActive"), UiText.Get("Common.FilterInactive") });
        _status.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[] { _add, _edit, _deactivate, _delete, _refresh, _status });
        _grid.MainView = _gridView;
        _grid.Dock = DockStyle.Fill;
        ThemeManager.ApplyToolbar(toolbar, _grid);
        ThemeManager.ApplyGrid(_gridView);
        ThemeManager.ApplyPrimaryButton(_add);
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
            var service = scope.ServiceProvider.GetRequiredService<PlanService>();
            var plans = await service.ListAsync(linked.Token);
            linked.Token.ThrowIfCancellationRequested();
            var filtered = _status.SelectedIndex switch
            {
                1 => plans.Where(plan => plan.IsActive),
                2 => plans.Where(plan => !plan.IsActive),
                _ => plans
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

    private async Task AddPlanAsync()
    {
        using var dialog = new PlanEditDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;
        await RunMutationAsync(async service => { await service.CreateAsync(dialog.Input, _lifetime.Token); });
    }

    private async Task EditPlanAsync()
    {
        var selected = SelectedPlan();
        if (selected is null) return;
        using var dialog = new PlanEditDialog(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;
        await RunMutationAsync(async service => { await service.UpdateAsync(selected.Id, dialog.Input, _lifetime.Token); });
    }

    private async Task DeactivatePlanAsync()
    {
        var selected = SelectedPlan();
        if (selected is null || !selected.IsActive) return;
        if (XtraMessageBox.Show(this, UiText.Get("Plan.DeactivateConfirm"), UiText.Get("Common.Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunMutationAsync(async service => { await service.DeactivateAsync(selected.Id, _lifetime.Token); });
    }

    private async Task DeletePlanAsync()
    {
        var selected = SelectedPlan();
        if (selected is null) return;
        if (XtraMessageBox.Show(this, UiText.Get("Plan.DeleteConfirm"), UiText.Get("Common.Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await RunMutationAsync(async service => { await service.DeleteAsync(selected.Id, _lifetime.Token); });
    }

    private async Task RunMutationAsync(Func<PlanService, Task> operation)
    {
        SetBusy(true);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await operation(scope.ServiceProvider.GetRequiredService<PlanService>());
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

    private PlanDto? SelectedPlan() => _gridView.GetFocusedRow() as PlanDto;

    private void SetCaptions()
    {
        if (_gridView.Columns[nameof(PlanDto.Id)] is { } id) id.Caption = UiText.Get("Common.PlanNumber");
        if (_gridView.Columns[nameof(PlanDto.Name)] is { } name) name.Caption = UiText.Get("Common.PlanName");
        if (_gridView.Columns[nameof(PlanDto.DurationDays)] is { } days) days.Caption = UiText.Get("Common.DurationDays");
        if (_gridView.Columns[nameof(PlanDto.Price)] is { } price)
        {
            price.Caption = UiText.Get("Common.Price");
            price.MinWidth = LogicalToDeviceUnits(115);
            price.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            price.DisplayFormat.FormatString = "n2";
        }
        if (_gridView.Columns[nameof(PlanDto.IsActive)] is { } active) active.Caption = UiText.Get("Common.Active");
        _gridView.BestFitColumns();
    }

    private void UpdateCommands()
    {
        var selected = SelectedPlan();
        var enabled = !_loading && !_busy;
        _edit.Enabled = enabled && selected is not null;
        _delete.Enabled = enabled && selected is not null;
        _deactivate.Enabled = enabled && selected?.IsActive == true;
        _add.Enabled = enabled;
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

internal sealed class PlanEditDialog : XtraForm
{
    private readonly TextEdit _name = new();
    private readonly SpinEdit _duration = new();
    private readonly SpinEdit _price = new();

    public PlanEditDialog(PlanDto? plan = null)
    {
        ThemeManager.ApplyForm(this);
        Text = plan is null ? UiText.Get("Common.AddPlan") : UiText.Get("Plan.EditTitle");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(420, 225);
        _name.Properties.MaxLength = 80;
        _duration.Properties.MinValue = 1;
        _duration.Properties.MaxValue = 3650;
        _duration.Properties.Increment = 1;
        _duration.EditValue = plan?.DurationDays ?? 30;
        _price.Properties.MinValue = 0;
        _price.Properties.MaxValue = 9_999_999_999.99m;
        _price.Properties.Increment = 10m;
        _price.Properties.IsFloatValue = true;
        _price.Properties.Mask.EditMask = "n2";
        _price.EditValue = plan?.Price ?? 0m;
        _name.Text = plan?.Name ?? string.Empty;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(layout, 0, UiText.Get("Common.PlanName"), _name);
        AddField(layout, 1, UiText.Get("Common.DurationDays"), _duration);
        AddField(layout, 2, UiText.Get("Common.Price"), _price);
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            TabIndex = 3,
            Margin = Padding.Empty
        };
        var save = new SimpleButton { Text = UiText.Get("Common.Save"), DialogResult = DialogResult.OK, Width = 100, Height = 30, TabIndex = 0 };
        var cancel = new SimpleButton { Text = UiText.Get("Common.Cancel"), DialogResult = DialogResult.Cancel, Width = 100, Height = 30, TabIndex = 1 };
        ThemeManager.ApplyPrimaryButton(save);
        save.Click += (_, _) => Input = new PlanInput(_name.Text, Convert.ToInt32(_duration.EditValue), Convert.ToDecimal(_price.EditValue));
        buttons.Controls.AddRange(new Control[] { cancel, save });
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
        ActiveControl = _name;
    }

    public PlanInput? Input { get; private set; }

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
