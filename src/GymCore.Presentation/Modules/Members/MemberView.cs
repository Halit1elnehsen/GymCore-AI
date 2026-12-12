using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Members;
using GymCore.Presentation.Common;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Members;

public sealed class MemberView : XtraUserControl
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly TextEdit _search = new();
    private readonly ComboBoxEdit _status = new();
    private readonly SimpleButton _add = Button("Yeni üye");
    private readonly SimpleButton _edit = Button("Düzenle");
    private readonly SimpleButton _deactivate = Button("Pasifleştir");
    private readonly SimpleButton _delete = Button("Sil");
    private readonly SimpleButton _refresh = Button("Yenile");
    private bool _loading;
    private bool _busy;

    public MemberView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        BuildLayout();
        Load += async (_, _) => await LoadAsync();
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await LoadAsync(); }
        };
        _status.SelectedIndexChanged += async (_, _) => await LoadAsync();
        _add.Click += async (_, _) => await AddMemberAsync();
        _edit.Click += async (_, _) => await EditMemberAsync();
        _deactivate.Click += async (_, _) => await DeactivateMemberAsync();
        _delete.Click += async (_, _) => await DeleteMemberAsync();
        _refresh.Click += async (_, _) => await LoadAsync();
        _gridView.FocusedRowChanged += (_, _) => UpdateCommands();
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8), WrapContents = false };
        _search.Width = 210;
        _search.Properties.NullValuePrompt = "Üye ara";
        _status.Width = 110;
        _status.Properties.Items.AddRange(new object[] { "Tümü", "Aktif", "Pasif" });
        _status.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[] { _add, _edit, _deactivate, _delete, _refresh, _search, _status });
        _grid.MainView = _gridView;
        _grid.Dock = DockStyle.Fill;
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        Controls.Add(_grid);
        Controls.Add(toolbar);
        UpdateCommands();
    }

    private async Task LoadAsync()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MemberService>();
            var members = await service.ListAsync(_search.Text, CancellationToken.None);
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
            UpdateCommands();
        }
    }

    private async Task AddMemberAsync()
    {
        using var dialog = new MemberEditDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;
        await RunMutationAsync(async service => { await service.CreateAsync(dialog.Input, CancellationToken.None); });
    }

    private async Task EditMemberAsync()
    {
        var selected = SelectedMember();
        if (selected is null) return;
        using var dialog = new MemberEditDialog(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Input is null) return;
        await RunMutationAsync(async service => { await service.UpdateAsync(selected.Id, dialog.Input, CancellationToken.None); });
    }

    private async Task DeactivateMemberAsync()
    {
        var selected = SelectedMember();
        if (selected is null || !selected.IsActive) return;
        if (XtraMessageBox.Show(this, "Üye geçmişi korunarak pasifleştirilsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunMutationAsync(async service => { await service.DeactivateAsync(selected.Id, CancellationToken.None); });
    }

    private async Task DeleteMemberAsync()
    {
        var selected = SelectedMember();
        if (selected is null) return;
        if (XtraMessageBox.Show(this, "Bu üye silinsin mi? Geçmiş kaydı olan üyeler silinemez.", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await RunMutationAsync(async service => { await service.DeleteAsync(selected.Id, CancellationToken.None); });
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
        if (_gridView.Columns[nameof(MemberDto.Id)] is { } id) id.Caption = "Üye No";
        if (_gridView.Columns[nameof(MemberDto.FullName)] is { } name) name.Caption = "Ad Soyad";
        if (_gridView.Columns[nameof(MemberDto.Phone)] is { } phone) phone.Caption = "Telefon";
        if (_gridView.Columns[nameof(MemberDto.Email)] is { } email) email.Caption = "E-posta";
        if (_gridView.Columns[nameof(MemberDto.IsActive)] is { } active) active.Caption = "Aktif";
        _gridView.BestFitColumns();
    }

    private void UpdateCommands()
    {
        var selected = SelectedMember();
        var enabled = !_loading && !_busy;
        _edit.Enabled = enabled && selected is not null;
        _delete.Enabled = enabled && selected is not null;
        _deactivate.Enabled = enabled && selected?.IsActive == true;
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
        Text = member is null ? "Yeni üye" : "Üye düzenle";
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
        AddField(layout, 0, "Ad Soyad", _fullName);
        AddField(layout, 1, "Telefon", _phone);
        AddField(layout, 2, "E-posta", _email);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK, Width = 90 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Width = 90 };
        save.Click += (_, _) => Input = new MemberInput(_fullName.Text, EmptyToNull(_phone.Text), EmptyToNull(_email.Text));
        buttons.Controls.AddRange(new Control[] { cancel, save });
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
    }

    public MemberInput? Input { get; private set; }

    private static void AddField(TableLayoutPanel layout, int row, string label, Control editor)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(new LabelControl { Text = label, Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) }, 0, row);
        editor.Dock = DockStyle.Fill;
        layout.Controls.Add(editor, 1, row);
    }

    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
