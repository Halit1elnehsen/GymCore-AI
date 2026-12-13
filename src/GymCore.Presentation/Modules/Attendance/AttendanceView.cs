using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation.Modules.Attendance;

public sealed class AttendanceView : XtraUserControl
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly LookUpEdit _member = new();
    private readonly ComboBoxEdit _status = new();
    private readonly LabelControl _summary = new() { Dock = DockStyle.Top, Height = 38, Padding = new Padding(8, 8, 0, 0) };
    private readonly GridControl _grid = new();
    private readonly GridView _gridView = new();
    private readonly SimpleButton _checkIn = new() { Text = UiText.Get("Attendance.CheckIn"), Width = 100, Height = 30 };
    private readonly SimpleButton _checkOut = new() { Text = UiText.Get("Attendance.CheckOut"), Width = 100, Height = 30 };
    private readonly SimpleButton _refresh = new() { Text = UiText.Get("Common.Refresh"), Width = 90, Height = 30 };
    private MemberDto[] _members = [];
    private VisitDto[] _visits = [];
    private bool _loading;
    private bool _busy;
    private bool _canCheckIn;
    private bool _hasOpenVisit;

    public AttendanceView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        Disposed += (_, _) => _lifetime.Cancel();
        BuildLayout();
        Load += async (_, _) => await LoadAsync(null);
        _member.EditValueChanged += async (_, _) => await LoadSelectedAsync();
        _status.SelectedIndexChanged += (_, _) => ApplyFilter();
        _checkIn.Click += async (_, _) => await CheckInAsync();
        _checkOut.Click += async (_, _) => await CheckOutAsync();
        _refresh.Click += async (_, _) => await LoadAsync(SelectedMember()?.Id);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 60,
            Padding = new Padding(16, 14, 12, 8),
            WrapContents = false,
            BackColor = ThemeManager.Canvas
        };

        _member.Width = 300;
        _member.Properties.NullText = UiText.Get("Attendance.ChooseMember");
        _member.Properties.ShowHeader = false;
        _member.Properties.SearchMode = DevExpress.XtraEditors.Controls.SearchMode.AutoSearch;
        _member.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(MemberDto.FullName), UiText.Get("Common.Member")));
        _status.Width = 135;
        _status.Properties.Items.AddRange(new object[] { UiText.Get("Attendance.AllVisits"), UiText.Get("Attendance.OpenVisits"), UiText.Get("Attendance.CompletedVisits") });
        _status.SelectedIndex = 0;
        toolbar.Controls.AddRange(new Control[] { _member, _checkIn, _checkOut, _refresh, _status });

        _grid.MainView = _gridView;
        _grid.Dock = DockStyle.Fill;
        _gridView.OptionsBehavior.Editable = false;
        ThemeManager.ApplyGrid(_gridView);
        ThemeManager.ApplyPrimaryButton(_checkIn);
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(VisitDto.CheckOutAt) && e.Value is null)
                e.DisplayText = UiText.Get("Attendance.Open");
        };

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(toolbar);
        UpdateCommands();
    }

    private async Task LoadAsync(long? selectedMemberId)
    {
        if (_loading) return;
        _loading = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            _members = (await scope.ServiceProvider.GetRequiredService<MemberService>()
                .ListAsync(null, _lifetime.Token)).ToArray();
            _member.Properties.DataSource = _members;
            _member.Properties.ValueMember = nameof(MemberDto.Id);
            _member.Properties.DisplayMember = nameof(MemberDto.FullName);
            var selected = _members.FirstOrDefault(item => item.Id == selectedMemberId) ?? _members.FirstOrDefault();
            _member.EditValue = selected?.Id;

            if (selected is null)
            {
                _visits = [];
                _canCheckIn = false;
                _hasOpenVisit = false;
                _summary.Text = UiText.Get("Attendance.SelectMemberHint");
                ApplyFilter();
                UpdateCommands();
            }
            else
            {
                await LoadSelectedCoreAsync(selected);
            }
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
        var member = SelectedMember();
        if (member is null)
        {
            _visits = [];
            _canCheckIn = false;
            _hasOpenVisit = false;
            _summary.Text = UiText.Get("Attendance.SelectMemberHint");
            ApplyFilter();
            UpdateCommands();
            return;
        }

        _loading = true;
        UpdateCommands();
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await LoadSelectedCoreAsync(member);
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

    private async Task LoadSelectedCoreAsync(MemberDto member)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var attendance = scope.ServiceProvider.GetRequiredService<AttendanceService>();
        var memberships = scope.ServiceProvider.GetRequiredService<MembershipService>();
        _visits = (await attendance.ListAsync(member.Id, _lifetime.Token)).ToArray();
        var valid = (await memberships.ListAsync(member.Id, _lifetime.Token))
            .Any(item => item.Status == "Active");
        var open = _visits.FirstOrDefault(item => item.CheckOutAt is null);
        _hasOpenVisit = open is not null;
        _canCheckIn = member.IsActive && valid && !_hasOpenVisit;
        var memberStatus = UiText.Get(member.IsActive ? "Attendance.ActiveMember" : "Attendance.InactiveMember");
        var membershipStatus = UiText.Get(valid ? "Attendance.ValidMembership" : "Attendance.InvalidMembership");
        var visitStatus = open is null ? UiText.Get("Attendance.NoVisit") : UiText.Format("Attendance.OpenVisitAt", open.CheckInAt);
        _summary.Text = UiText.Format("Attendance.MemberSummary", memberStatus, membershipStatus, visitStatus);
        ApplyFilter();
        UpdateCommands();
    }

    private async Task CheckInAsync()
    {
        var member = SelectedMember();
        if (member is null) return;
        SetBusy(true);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AttendanceService>()
                .CheckInAsync(member.Id, _lifetime.Token);
            await LoadAsync(member.Id);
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

    private async Task CheckOutAsync()
    {
        var member = SelectedMember();
        if (member is null) return;
        SetBusy(true);
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AttendanceService>()
                .CheckOutAsync(member.Id, _lifetime.Token);
            await LoadAsync(member.Id);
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

    private void ApplyFilter()
    {
        _grid.DataSource = _status.SelectedIndex switch
        {
            1 => _visits.Where(item => item.CheckOutAt is null).ToArray(),
            2 => _visits.Where(item => item.CheckOutAt is not null).ToArray(),
            _ => _visits
        };
        SetCaptions();
    }

    private MemberDto? SelectedMember() => _member.GetSelectedDataRow() as MemberDto;

    private void SetCaptions()
    {
        if (_gridView.Columns[nameof(VisitDto.Id)] is { } id) id.Caption = UiText.Get("Attendance.Number");
        if (_gridView.Columns[nameof(VisitDto.MembershipId)] is { } membership) membership.Visible = false;
        if (_gridView.Columns[nameof(VisitDto.MemberId)] is { } memberId) memberId.Visible = false;
        if (_gridView.Columns[nameof(VisitDto.MemberName)] is { } member) member.Caption = UiText.Get("Common.Member");
        if (_gridView.Columns[nameof(VisitDto.CheckInAt)] is { } checkIn)
        {
            checkIn.Caption = UiText.Get("Attendance.CheckInAt");
            checkIn.DisplayFormat.FormatString = "g";
        }
        if (_gridView.Columns[nameof(VisitDto.CheckOutAt)] is { } checkOut)
        {
            checkOut.Caption = UiText.Get("Attendance.CheckOutAt");
            checkOut.DisplayFormat.FormatString = "g";
        }
        _gridView.BestFitColumns();
    }

    private void UpdateCommands()
    {
        var enabled = !_loading && !_busy;
        _member.Enabled = enabled;
        _status.Enabled = enabled;
        _refresh.Enabled = enabled;
        _checkIn.Enabled = enabled && _canCheckIn && !_hasOpenVisit;
        _checkOut.Enabled = enabled && _hasOpenVisit;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateCommands();
    }
}
