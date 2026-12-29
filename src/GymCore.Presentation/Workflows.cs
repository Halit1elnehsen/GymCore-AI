using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Domain.Payments;
using GymCore.Presentation.Common;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation;

public sealed partial class MainForm
{
    static ComboBox Options(IEnumerable<string> choices, int selection = 0)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        box.Items.AddRange(choices.ToArray());
        if (box.Items.Count > 0) box.SelectedIndex = selection;
        return box;
    }
    static NumericUpDown Number(decimal value, int digits = 2) => new() { Maximum = 9_999_999_999.99m, DecimalPlaces = digits, Value = value, Minimum = 0 };
    bool Edit(string heading, params (string Caption, Control Field)[] fields)
    {
        UseWaitCursor = false;
        using var dialog = new Form
        {
            Text = heading,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false,
            Font = Font,
            BackColor = Canvas,
            ClientSize = new Size(532, 96 + fields.Length * 52)
        };
        ApplicationBranding.Apply(dialog);
        int y = 25;
        foreach (var (label, input) in fields)
        {
            var caption = Caption(label, 10); caption.Location = new Point(20, y + 3);
            input.SetBounds(166, y, 342, 32);
            input.AccessibleName = label;
            dialog.Controls.AddRange([caption, input]);
            y += 52;
        }
        var ok = new Button { Text = "Kaydet", DialogResult = DialogResult.OK, BackColor = Purple, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var cancel = new Button { Text = "Vazgeç", DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        ok.SetBounds(388, y, 120, 40); cancel.SetBounds(256, y, 120, 40);
        dialog.Controls.AddRange([ok, cancel]);
        ok.Tag = "primary";
        AppTheme.Apply(dialog);
        dialog.AcceptButton = ok; dialog.CancelButton = cancel;
        return dialog.ShowDialog(this) == DialogResult.OK;
    }
    async Task Confirm(string name, Func<Task> change)
    {
        UseWaitCursor = false;
        if (MessageBox.Show(this, name + " işlemini onaylıyor musunuz?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await change();
        await RefreshPage();
    }
    MemberStatusFilter memberFilter = MemberStatusFilter.All;

    async Task Members(IServiceProvider sp)
    {
        var rows = await sp.GetRequiredService<MemberService>().ListAsync(query, Ct, memberFilter);
        var grid = Table(rows, ("Ad soyad", r => r.FullName), ("Telefon", r => r.Phone), ("E-posta", r => r.Email), ("Durum", r => r.IsActive ? "Aktif" : "Pasif"));
        body.Controls.Add(grid);
        var search = new TextBox { PlaceholderText = "Üye ara", Text = query, Width = 154, Margin = new Padding(2, 9, 5, 0) };
        var filter = Options(["Tümü", "Aktif", "Pasif"], (int)memberFilter);
        filter.AccessibleName = "Üye durumu filtresi";
        filter.Width = 104;
        filter.Margin = new Padding(2, 9, 6, 0);
        filter.SelectedIndexChanged += async (_, _) => await Run(_ =>
        {
            memberFilter = (MemberStatusFilter)filter.SelectedIndex;
            query = search.Text;
            return RefreshPage();
        });
        ConfigureMemberSearch(search);
        tools.Controls.AddRange([filter, search, ActionButton("Yeni üye", s => EditMember(s, null), true)]);
        Command<MemberDto>(grid, "Üye detayları", MemberDetails);
        Command<MemberDto>(grid, "Düzenle", EditMember);
        Operations<MemberDto>(grid, (menu, row) =>
        {
            if (row.IsActive)
                MenuAction(menu, "Pasife al", s => Confirm(row.FullName + " • Pasife alma", () => s.GetRequiredService<MemberService>().DeactivateAsync(row.Id, Ct)));
            else
                MenuAction(menu, "Aktifleştir", s => Confirm(row.FullName + " • Aktifleştirme", () => s.GetRequiredService<MemberService>().ActivateAsync(row.Id, Ct)));
            MenuAction(menu, "Sil", async s =>
            {
                var service = s.GetRequiredService<MemberService>();
                if (await service.HasHistoryAsync(row.Id, Ct))
                {
                    Explain("Bu üyenin geçmiş işlem kayıtları var. Kalıcı olarak silinemez. Geçmişi korumak için pasife alabilirsiniz.");
                    return;
                }
                await Confirm(row.FullName + " • Geri alınamaz kalıcı silme", () => service.DeleteAsync(row.Id, Ct));
            });
        });
        void ShowSelectionState()
        {
            var row = grid.CurrentRow?.Tag as MemberDto;
            status.Text = rows.Count + " kayıt   •   " + (row is { IsActive: false }
                ? "Seçilen üye zaten pasif. İşlemler menüsünden aktifleştirebilirsiniz."
                : "Durum değişikliği ve silme için İşlemler menüsünü kullanın.");
        }
        grid.SelectionChanged += (_, _) => ShowSelectionState();
        grid.CurrentCellChanged += (_, _) => ShowSelectionState();
        ShowSelectionState();
    }

    void ConfigureMemberSearch(TextBox search)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 350 };
        async Task SearchNow()
        {
            timer.Stop();
            if (search.IsDisposed) return;
            if (busy) { timer.Start(); return; }
            await Run(_ => { query = search.Text; return RefreshPage(); });
        }
        search.TextChanged += (_, _) => { timer.Stop(); timer.Start(); };
        search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SearchNow(); }
        };
        timer.Tick += async (_, _) => await SearchNow();
        search.Disposed += (_, _) => { timer.Stop(); timer.Dispose(); };
    }

    async Task EditMember(IServiceProvider sp, MemberDto? row)
    {
        var name = new TextBox { Text = row?.FullName ?? "" };
        var phone = new TextBox { Text = row?.Phone ?? "" };
        var mail = new TextBox { Text = row?.Email ?? "" };
        if (!Edit(row == null ? "Yeni üye" : "Üye düzenle", ("Ad soyad", name), ("Telefon", phone), ("E-posta", mail))) return;
        var service = sp.GetRequiredService<MemberService>();
        var input = new MemberInput(name.Text.Trim(), phone.Text.Trim() is "" ? null : phone.Text.Trim(), mail.Text.Trim() is "" ? null : mail.Text.Trim());
        if (row == null) await service.CreateAsync(input, Ct); else await service.UpdateAsync(row.Id, input, Ct);
        query = "";
        if (row is null) memberFilter = MemberStatusFilter.All;
        await RefreshPage();
    }
    async Task Plans(IServiceProvider sp)
    {
        var rows = await sp.GetRequiredService<PlanService>().ListAsync(Ct);
        var grid = Table(rows, ("Paket", r => r.Name), ("Süre", r => r.DurationDays + " gün"), ("Fiyat", r => r.Price.ToString("C")), ("Durum", r => r.IsActive ? "Aktif" : "Pasif"));
        body.Controls.Add(grid);
        tools.Controls.Add(ActionButton("Yeni paket", s => EditPlan(s, null), true));
        Command<PlanDto>(grid, "Düzenle", EditPlan);
        Operations<PlanDto>(grid, (menu, row) =>
        {
            if (row.IsActive)
                MenuAction(menu, "Pasife al", s => Confirm(row.Name + " • Pasife alma", () => s.GetRequiredService<PlanService>().DeactivateAsync(row.Id, Ct)));
            else menu.Items.Add(new ToolStripMenuItem("Bu paket zaten pasif") { Enabled = false });
            MenuAction(menu, "Sil", s => Confirm(row.Name + " • Silme", () => s.GetRequiredService<PlanService>().DeleteAsync(row.Id, Ct)));
        });
    }
    async Task EditPlan(IServiceProvider sp, PlanDto? row)
    {
        var name = new TextBox { Text = row?.Name ?? "" };
        var days = Number(row?.DurationDays ?? 30, 0); days.Maximum = 3650; days.Minimum = 1;
        var price = Number(row?.Price ?? 0);
        if (!Edit(row == null ? "Yeni paket" : "Paket düzenle", ("Paket adı", name), ("Süre (gün)", days), ("Fiyat (₺)", price))) return;
        var service = sp.GetRequiredService<PlanService>();
        var input = new PlanInput(name.Text.Trim(), (int)days.Value, price.Value);
        if (row == null) await service.CreateAsync(input, Ct); else await service.UpdateAsync(row.Id, input, Ct);
        await RefreshPage();
    }
    async Task Sell(IServiceProvider sp, long? id)
    {
        var members = (await sp.GetRequiredService<MemberService>().ListAsync(null, Ct)).Where(x => x.IsActive && (id == null || x.Id == id)).ToArray();
        var plans = (await sp.GetRequiredService<PlanService>().ListAsync(Ct)).Where(x => x.IsActive).ToArray();
        if (members.Length == 0 || plans.Length == 0) { status.Text = "Aktif üye ve aktif paket gereklidir."; return; }
        var member = Options(members.Select(x => $"{x.FullName}  •  #{x.Id}"));
        var plan = Options(plans.Select(x => $"{x.Name}  •  {x.DurationDays} gün  •  {x.Price:C}"));
        var service = sp.GetRequiredService<MembershipService>();
        var today = sp.GetRequiredService<IClock>().Today;
        var start = id.HasValue ? await service.GetRenewalSuggestionAsync(id.Value, Ct) : today;
        var date = new DateTimePicker { Format = DateTimePickerFormat.Short, MinDate = today.ToDateTime(TimeOnly.MinValue), Value = start.ToDateTime(TimeOnly.MinValue) };
        if (!Edit("Üyelik satışı", ("Üye", member), ("Paket", plan), ("Başlangıç", date))) return;
        await service.SellAsync(members[member.SelectedIndex].Id, plans[plan.SelectedIndex].Id, DateOnly.FromDateTime(date.Value), Ct);
        await LoadPage(3);
    }
    static string State(string key) => key switch { "Active" => "Aktif", "Upcoming" => "Yaklaşan", "Frozen" => "Dondurulmuş", "Expired" => "Süresi doldu", "Cancelled" => "İptal", _ => key };
    async Task Subscriptions(IServiceProvider sp)
    {
        var rows = await sp.GetRequiredService<MembershipService>().ListAsync(null, Ct);
        var grid = Table(rows, ("Üye", r => r.MemberName), ("Paket", r => r.PlanName), ("Başlangıç", r => r.StartDate), ("Son gün", r => r.LastValidDay),
            ("Tutar", r => r.AgreedPrice.ToString("C")), ("Kalan", r => r.Balance.ToString("C")), ("Durum", r => State(r.Status)));
        body.Controls.Add(grid);
        if (page == 3)
        {
            tools.Controls.Add(ActionButton("Yeni üyelik", s => Sell(s, null), true));
            Command<MembershipDto>(grid, "Üyeliği yenile", (s, row) => Sell(s, row.MemberId));
            Command<MembershipDto>(grid, "Ödeme al", Pay);
            Operations<MembershipDto>(grid, (menu, row) =>
            {
                MenuAction(menu, "Üyelik detayları", (s) => MembershipDetails(s, row, 0));
                if (row.Status == "Active" || row.HasPendingFreeze || row.Status == "Upcoming" && row.Balance == row.AgreedPrice)
                    menu.Items.Add(new ToolStripSeparator());
                if (row.Status == "Active" && !row.HasPendingFreeze)
                    MenuAction(menu, "Dondur", s => Freeze(s, row));
                if (row.HasPendingFreeze)
                    MenuAction(menu, "Dondurmayı kaldır", s => Confirm(row.MemberName + " • Dondurmayı kaldırma", () => s.GetRequiredService<MembershipService>().ReleaseFreezeAsync(row.Id, Ct)));
                if (row.Status == "Upcoming" && row.Balance == row.AgreedPrice)
                    MenuAction(menu, "İptal et", s => Confirm(row.MemberName + " • Üyelik iptali", () => s.GetRequiredService<MembershipService>().CancelAsync(row.Id, Ct)));
            });
            status.Text = "Geçmiş ve durum işlemleri için İşlemler menüsünü açın.";
        }
        else
        {
            Command<MembershipDto>(grid, "Ödeme al", Pay, true);
            Command<MembershipDto>(grid, "Ödeme detayları", (s, row) => MembershipDetails(s, row, 1));
            status.Text = "Tahsilat için üyeliği, geçmiş için Ödeme detayları seçeneğini kullanın.";
        }
    }

    static readonly string[] Methods = ["Nakit", "Kart", "Havale"];
    async Task Pay(IServiceProvider sp, MembershipDto row)
    {
        row = await sp.GetRequiredService<MembershipService>().GetAsync(row.Id, Ct)
            ?? throw new InvalidOperationException("Membership is no longer available.");
        if (row.Status == "Cancelled") { Explain("İptal edilmiş üyelik için ödeme alınamaz."); return; }
        if (row.Balance <= 0) { Explain("Bu üyeliğin kalan borcu yok. Yeni ödeme alınmasına gerek yok."); return; }
        var amount = Number(row.Balance); amount.Maximum = row.Balance;
        var method = Options(Methods);
        if (!Edit(row.MemberName + " • " + row.PlanName + " • Kalan " + row.Balance.ToString("C"), ("Tutar (₺)", amount), ("Yöntem", method))) return;
        await sp.GetRequiredService<PaymentService>().RecordPaymentAsync(row.Id, amount.Value, (PaymentMethod)method.SelectedIndex, Ct);
        await RefreshPage();
        status.Text = "Ödeme kaydedildi. Kalan borç: " +
            (await sp.GetRequiredService<PaymentService>().GetBalanceAsync(row.Id, Ct)).ToString("C") +
            ". Genel Bakış güncel verilerden hesaplanır.";
    }
    async Task Visits(IServiceProvider sp)
    {
        var visits = await sp.GetRequiredService<AttendanceService>().ListAsync(null, Ct);
        var people = (await sp.GetRequiredService<MemberService>().ListAsync(null, Ct)).Where(x => x.IsActive).ToArray();
        var grid = Table(visits, ("Üye", x => x.MemberName), ("Giriş", x => UiText.SalonTime(x.CheckInAt).ToString("g")), ("Çıkış", x => x.CheckOutAt is { } t ? UiText.SalonTime(t).ToString("g") : "İçeride"));
        body.Controls.Add(grid);
        var pick = Options(people.Select(r => $"{r.FullName} • #{r.Id}"), -1);
        pick.Width = 225; pick.Margin = new Padding(3, 9, 6, 0);
        tools.Controls.Add(pick);
        tools.Controls.Add(ActionButton("Giriş yap", async s =>
        {
            if (pick.SelectedIndex < 0) { status.Text = "Giriş için listeden üye seçin."; return; }
            await s.GetRequiredService<AttendanceService>().CheckInAsync(people[pick.SelectedIndex].Id, Ct);
            await RefreshPage();
        }, true));
        Command<VisitDto>(grid, "Çıkış yap", async (s, r) =>
        {
            if (r.CheckOutAt != null) { status.Text = "İçeride görünen bir kayıt seçin."; return; }
            await s.GetRequiredService<AttendanceService>().CheckOutAsync(r.MemberId, Ct);
            await RefreshPage();
        });
        status.Text = "Giriş için listeden kişi, çıkış için tablodan açık kayıt seçin.";
    }
    void Analysis(IServiceProvider sp)
    {
        var today = sp.GetRequiredService<IClock>().Today.ToDateTime(TimeOnly.MinValue);
        var from = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 132, Value = today.AddDays(-29) };
        var to = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 132, Value = today };
        var output = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            ForeColor = Ink,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 12),
            Text = "\n   Gemini  •  Salon performansı\n\n   Yalnızca toplu ölçümler gönderilir. Üye isimleri paylaşılmaz."
        };
        var host = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Surface };
        var progress = new AnalysisProgress();
        host.Controls.AddRange([output, progress]);
        body.Controls.Add(host);
        Button? analyze = null;
        analyze = ActionButton("Analiz oluştur", async s =>
        {
            if (to.Value.Date < from.Value.Date || (to.Value.Date - from.Value.Date).Days >= 365)
            {
                status.Text = "1–365 günlük geçerli bir aralık seçin.";
                return;
            }
            analyze!.Enabled = from.Enabled = to.Enabled = false;
            analyze.Text = "Analiz ediliyor…";
            progress.Visible = true;
            progress.BringToFront();
            status.Text = "Gemini yanıtı bekleniyor. Uygulama çalışıyor.";
            try
            {
                var result = await s.GetRequiredService<BusinessAnalysisService>().AnalyzeAsync(
                    DateOnly.FromDateTime(from.Value), DateOnly.FromDateTime(to.Value), Ct);
                if (output.IsDisposed) return;
                output.Text = "\n" + result.Summary + "\n\nBULGULAR\n• " + string.Join("\n• ", result.Findings)
                    + "\n\nÖNERİLER\n• " + string.Join("\n• ", result.Recommendations) + "\n\n" + result.Limitations;
                status.Text = "Analiz tamamlandı • Gerçek Gemini yanıtı";
            }
            finally
            {
                if (!progress.IsDisposed) progress.Visible = false;
                if (!analyze.IsDisposed)
                {
                    analyze.Text = "Analiz oluştur";
                    analyze.Enabled = from.Enabled = to.Enabled = true;
                }
            }
        }, true);
        tools.Controls.AddRange([from, to, analyze]);
    }
}
