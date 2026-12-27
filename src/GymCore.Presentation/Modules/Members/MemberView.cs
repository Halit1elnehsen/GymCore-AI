using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Members;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Members;

public sealed class MemberView : XtraUserControl, INavigationAware
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly TextEdit _search = new();
    private readonly ComboBoxEdit _status = new();
    private readonly SimpleButton _add = Button(UiText.Get("Common.AddMember"));
    private readonly SimpleButton _sale = Button("Üyelik başlat");
    private readonly SimpleButton _edit = Button(UiText.Get("Common.Edit"));
    private readonly SimpleButton _deactivate = Button(UiText.Get("Common.Deactivate"));
    private readonly SimpleButton _delete = Button(UiText.Get("Common.Delete"));
    private readonly SimpleButton _refresh = Button(UiText.Get("Common.Refresh"));
    private bool _loading;
    private bool _busy;

    public MemberView(IServiceScopeFactory scopeFactory, Func<long, Task> openSale)
    {
        _scopeFactory = scopeFactory;
        Disposed += (_, _) => _lifetime.Cancel();
        BuildLayout();
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await LoadAsync(); }
        };
        _status.SelectedIndexChanged += async (_, _) => await LoadAsync();
        _add.Click += async (_, _) => await AddMemberAsync();
        _sale.Click += async (_, _) =>
        {
            if (SelectedMember() is { IsActive: true } member) await openSale(member.Id);
            else XtraMessageBox.Show(this, "Üyelik başlatmak için aktif bir üye seçin.", "Üyelik");
        };
        _edit.Click += async (_, _) => await EditMemberAsync();
        _deactivate.Click += async (_, _) => await DeactivateMemberAsync();
        _delete.Click += async (_, _) => await DeleteMemberAsync();
        _refresh.Click += async (_, _) => await LoadAsync();
        _gridView.FocusedRowChanged += (_, _) => UpdateCommands();
    }

    public Task OnNavigatedToAsync(CancellationToken ct) =>
        _busy || IsDisposed ? Task.CompletedTask : LoadAsync(ct);

    public Task OpenAddMemberAsync() => AddMemberAsync();

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, BackColor = ThemeManager.Canvas };
        _grid.AccessibleName = UiText.Get("Nav.Members");
        _status.AccessibleName = UiText.Get("Common.Status");
        _search.AccessibleName = UiText.Get("Common.SearchMembers");
        _search.Width = 210;
        _search.Properties.NullValuePrompt = UiText.Get("Common.SearchMembers");
        _status.Width = 110;
        _status.Properties.Items.AddRange(new object[] { UiText.Get("Common.FilterAll"), UiText.Get("Common.FilterActive"), UiText.Get("Common.FilterInactive") });
        _status.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[] { _add, _sale, _edit, _deactivate, _delete, _refresh, _search, _status });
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
            var service = scope.ServiceProvider.GetRequiredService<MemberService>();
            var members = await service.ListAsync(_search.Text, linked.Token);
            linked.Token.ThrowIfCancellationRequested();
            var filtered = _status.SelectedIndex switch
            {
                1 => members.Where(member => member.IsActive),
                2 => members.Where(member => !member.IsActive),
                _ => members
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

    private async Task AddMemberAsync()
    {
        using var dialog = new MemberEditDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;
        await RunMutationAsync(async service => { await service.CreateAsync(dialog.Input, _lifetime.Token); });
    }

    private async Task EditMemberAsync()
    {
        var selected = SelectedMember();
        if (selected is null) return;
        using var dialog = new MemberEditDialog(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;
        await RunMutationAsync(async service => { await service.UpdateAsync(selected.Id, dialog.Input, _lifetime.Token); });
    }

    private async Task DeactivateMemberAsync()
    {
        var selected = SelectedMember();
        if (selected is null || !selected.IsActive) return;
        if (XtraMessageBox.Show(this, UiText.Get("Member.DeactivateConfirm"), UiText.Get("Common.Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunMutationAsync(async service => { await service.DeactivateAsync(selected.Id, _lifetime.Token); });
    }

    private async Task DeleteMemberAsync()
    {
        var selected = SelectedMember();
        if (selected is null) return;
        if (XtraMessageBox.Show(this, UiText.Get("Member.DeleteConfirm"), UiText.Get("Common.Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await RunMutationAsync(async service => { await service.DeleteAsync(selected.Id, _lifetime.Token); });
    }

    private async Task RunMutationAsync(Func<MemberService, Task> operation)
    {
        SetBusy(true);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await operation(scope.ServiceProvider.GetRequiredService<MemberService>());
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

    private MemberDto? SelectedMember() => _gridView.GetFocusedRow() as MemberDto;

    private void SetCaptions()
    {
        if (_gridView.Columns[nameof(MemberDto.Id)] is { } id) id.Caption = UiText.Get("Common.MemberNumber");
        if (_gridView.Columns[nameof(MemberDto.FullName)] is { } name) name.Caption = UiText.Get("Common.FullName");
        if (_gridView.Columns[nameof(MemberDto.Phone)] is { } phone) phone.Caption = UiText.Get("Common.Phone");
        if (_gridView.Columns[nameof(MemberDto.Email)] is { } email) email.Caption = UiText.Get("Common.Email");
        if (_gridView.Columns[nameof(MemberDto.IsActive)] is { } active) active.Caption = UiText.Get("Common.Active");
        _gridView.BestFitColumns();
    }

    private void UpdateCommands()
    {
        var selected = SelectedMember();
        var enabled = !_loading && !_busy;
        _edit.Enabled = enabled && selected is not null;
        _delete.Enabled = enabled && selected is not null;
        _deactivate.Enabled = enabled && selected?.IsActive == true;
        _sale.Enabled = enabled;
        _add.Enabled = enabled;
        _refresh.Enabled = enabled;
        _search.Enabled = enabled;
        _status.Enabled = enabled;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateCommands();
    }

    private static SimpleButton Button(string text) => new() { Text = text, Width = 105, Height = 30, Margin = new Padding(2, 1, 2, 1) };
}

internal sealed class MemberEditDialog : XtraForm
{
    private readonly TextEdit _fullName = new();
    private readonly TextEdit _phone = new();
    private readonly TextEdit _email = new();

    public MemberEditDialog(MemberDto? member = null)
    {
        ThemeManager.ApplyForm(this);
        Text = member is null ? UiText.Get("Common.AddMember") : UiText.Get("Member.EditTitle");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(420, 225);
        _fullName.Properties.MaxLength = 120;
        _phone.Properties.MaxLength = 30;
        _email.Properties.MaxLength = 254;
        _fullName.Text = member?.FullName ?? string.Empty;
        _phone.Text = member?.Phone ?? string.Empty;
        _email.Text = member?.Email ?? string.Empty;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(layout, 0, UiText.Get("Common.FullName"), _fullName);
        AddField(layout, 1, UiText.Get("Member.PhoneLabel"), _phone);
        AddField(layout, 2, UiText.Get("Member.EmailLabel"), _email);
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
        save.Click += (_, _) => Input = new MemberInput(_fullName.Text, EmptyToNull(_phone.Text), EmptyToNull(_email.Text));
        buttons.Controls.AddRange(new Control[] { cancel, save });
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
        ActiveControl = _fullName;
    }

    public MemberInput? Input { get; private set; }

    private static void AddField(TableLayoutPanel layout, int row, string label, Control editor)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(new LabelControl { Text = label, Anchor = AnchorStyles.Left, TabStop = false }, 0, row);
        editor.TabIndex = row;
        editor.AccessibleName = label;
        editor.Dock = DockStyle.Fill;
        layout.Controls.Add(editor, 1, row);
    }

    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
