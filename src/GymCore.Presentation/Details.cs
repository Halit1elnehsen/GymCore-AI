using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Domain.Common;
using GymCore.Presentation.Common;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.Presentation;

public sealed partial class MainForm
{
    (Form Form, TabControl Tabs, FlowLayoutPanel Footer) DetailsWindow(string heading)
    {
        var form = new Form
        {
            Text = heading,
            StartPosition = FormStartPosition.CenterParent,
            Font = Font,
            BackColor = Canvas,
            Size = new Size(960, 600),
            MinimumSize = new Size(680, 420),
            AutoScaleMode = AutoScaleMode.Dpi
        };
        ApplicationBranding.Apply(form);
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 55,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            BackColor = Canvas
        };
        var close = new Button
        {
            Text = "Kapat",
            DialogResult = DialogResult.Cancel,
            Width = 108,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Ink
        };
        footer.Controls.Add(close);
        form.CancelButton = close;
        var tabs = new ThemedTabs { Dock = DockStyle.Fill, AccessibleName = "Kayıt detayları", Padding = new Point(16, 8) };
        form.Controls.Add(tabs);
        form.Controls.Add(footer);
        return (form, tabs, footer);
    }

    static void AddDetailTab(TabControl tabs, string name, Control content)
    {
        var tab = new TabPage(name) { BackColor = Color.White, Padding = new Padding(10) };
        content.Dock = DockStyle.Fill;
        content.AccessibleName = name;
        tab.Controls.Add(content);
        tabs.TabPages.Add(tab);
    }

    Control DetailText(string value) => new RichTextBox
    {
        Text = value,
        Multiline = true,
        ReadOnly = true,
        BorderStyle = BorderStyle.None,
        BackColor = Color.White,
        ForeColor = Ink,
        Font = new Font("Segoe UI", 11),
        ScrollBars = RichTextBoxScrollBars.Vertical,
        DetectUrls = false,
        TabStop = true
    };

    async Task MemberDetails(IServiceProvider sp, MemberDto selected)
    {
        var member = (await sp.GetRequiredService<MemberService>().ListAsync(null, Ct)).FirstOrDefault(x => x.Id == selected.Id)
            ?? throw new DomainException("member.not_found");
        var service = sp.GetRequiredService<MembershipService>();
        var subscriptions = await service.ListAsync(member.Id, Ct);
        var payments = new List<(string Plan, PaymentDto Payment)>();
        var freezes = new List<(string Plan, MembershipFreezeDto Freeze)>();
        foreach (var membership in subscriptions)
        {
            payments.AddRange((await sp.GetRequiredService<PaymentService>().ListAsync(membership.Id, Ct)).Select(x => (membership.PlanName, x)));
            freezes.AddRange((await service.GetFreezeHistoryAsync(membership.Id, Ct)).Select(x => (membership.PlanName, x)));
        }
        var window = DetailsWindow(member.FullName + " • Üye detayları");
        using var form = window.Form;
        AddDetailTab(window.Tabs, "Üye", DetailText(string.Join(Environment.NewLine, new[]{
            $"Üye numarası   {member.Id}", "",
            $"Ad soyad   {member.FullName}",
            $"Telefon   {member.Phone??"—"}",
            $"E-posta   {member.Email??"—"}",
            $"Durum   {(member.IsActive?"Aktif":"Pasif")}", "",
            $"{subscriptions.Count} üyelik kaydı"
        })));
        AddDetailTab(window.Tabs, "Üyelikler", Table(subscriptions, ("Paket", x => x.PlanName), ("Başlangıç", x => x.StartDate),
            ("Son gün", x => x.LastValidDay), ("Kalan", x => x.Balance.ToString("C")), ("Durum", x => State(x.Status))));
        AddDetailTab(window.Tabs, "Ödeme geçmişi", Table(payments, ("Paket", x => x.Plan), ("Tarih", x => UiText.SalonTime(x.Payment.PaidAt).ToString("g")),
            ("Tutar", x => x.Payment.Amount.ToString("C")), ("Yöntem", x => Methods[(int)x.Payment.Method])));
        AddDetailTab(window.Tabs, "Dondurma geçmişi", Table(freezes, ("Paket", x => x.Plan), ("Başlangıç", x => x.Freeze.StartDate),
            ("Bitiş (hariç)", x => x.Freeze.EndDateExclusive), ("Neden", x => x.Freeze.Reason), ("Kaldırıldığı gün", x => x.Freeze.ReleasedOn), ("Uzatma (gün)", x => x.Freeze.ExtensionDays)));
        var sale = new Button
        {
            Text = "Yeni üyelik",
            DialogResult = DialogResult.Yes,
            Width = 128,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Purple,
            ForeColor = Color.White,
            Tag = "primary",
            Enabled = member.IsActive
        };
        window.Footer.Controls.Add(sale);
        if (!member.IsActive) window.Footer.Controls.Add(Caption("Üye pasif. Önce İşlemler menüsünden aktifleştirin.", 9));
        AppTheme.Apply(form);
        if (form.ShowDialog(this) == DialogResult.Yes) await Sell(sp, member.Id);
        else await RefreshPage();
    }

    async Task MembershipDetails(IServiceProvider sp, MembershipDto selected, int tab)
    {
        var service = sp.GetRequiredService<MembershipService>();
        var current = await service.GetAsync(selected.Id, Ct) ?? throw new DomainException("membership.not_found");
        var payments = await sp.GetRequiredService<PaymentService>().ListAsync(current.Id, Ct);
        var freezes = await service.GetFreezeHistoryAsync(current.Id, Ct);
        var window = DetailsWindow(current.MemberName + " • Üyelik detayları");
        using var form = window.Form;
        AddDetailTab(window.Tabs, "Üyelik", DetailText(string.Join(Environment.NewLine, new[]{
            $"Üyelik numarası   {current.Id}", "",
            $"Üye   {current.MemberName}", $"Paket   {current.PlanName}",
            $"Başlangıç   {current.StartDate:d}", $"Son geçerli gün   {current.LastValidDay:d}",
            $"Durum   {State(current.Status)}", "",
            $"Satış tutarı   {current.AgreedPrice:C}", $"Kalan borç   {current.Balance:C}"
        })));
        AddDetailTab(window.Tabs, "Ödeme geçmişi", Table(payments, ("Tarih", x => UiText.SalonTime(x.PaidAt).ToString("g")),
            ("Tutar", x => x.Amount.ToString("C")), ("Yöntem", x => Methods[(int)x.Method])));
        AddDetailTab(window.Tabs, "Dondurma geçmişi", Table(freezes, ("Başlangıç", x => x.StartDate), ("Bitiş (hariç)", x => x.EndDateExclusive),
            ("Neden", x => x.Reason), ("Kaldırıldığı gün", x => x.ReleasedOn), ("Uzatma (gün)", x => x.ExtensionDays)));
        window.Tabs.SelectedIndex = tab;
        AppTheme.Apply(form);
        form.ShowDialog(this);
        await RefreshPage();
    }
}
