using GymCore.Application.Abstractions;
using GymCore.Application.Memberships;
using GymCore.Presentation.Common;
using Microsoft.Extensions.DependencyInjection;
namespace GymCore.Presentation;

public sealed partial class MainForm
{
    void Explain(string text)
    {
        status.Text = text;
        MessageBox.Show(this,text,"GymCore AI",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }

    async Task Freeze(IServiceProvider sp, MembershipDto row)
    {
        var service=sp.GetRequiredService<MembershipService>();
        var today=sp.GetRequiredService<IClock>().Today;
        var current=await service.GetAsync(row.Id,Ct);
        if(current is null || current.Status!="Active")
        {
            Explain("Dondurmak için şu anda geçerli ve dondurulmamış bir üyelik seçin.");
            return;
        }
        var start=new DateTimePicker { Format=DateTimePickerFormat.Short,MinDate=today.ToDateTime(TimeOnly.MinValue),
            MaxDate=current.LastValidDay.ToDateTime(TimeOnly.MinValue),Value=today.ToDateTime(TimeOnly.MinValue) };
        var end=new DateTimePicker { Format=DateTimePickerFormat.Short,MinDate=today.AddDays(1).ToDateTime(TimeOnly.MinValue),
            Value=today.AddDays(7).ToDateTime(TimeOnly.MinValue) };
        var reason=new TextBox { MaxLength=300 };
        if(!Edit(row.MemberName+" • Üyelik dondurma",("Başlangıç (dahil)",start),("Bitiş (hariç)",end),("Neden",reason)))return;
        await service.FreezeAsync(row.Id,DateOnly.FromDateTime(start.Value),DateOnly.FromDateTime(end.Value),reason.Text,Ct);
        await RefreshPage();
        status.Text="Dondurma kaydedildi. Geçici giriş engeli ve yeni bitiş tarihi uygulandı.";
    }

    async Task FreezeHistory(IServiceProvider sp, MembershipDto row)
    {
        var rows=await sp.GetRequiredService<MembershipService>().GetFreezeHistoryAsync(row.Id,Ct);
        using var form=new Form { Text=row.MemberName+" • Dondurma geçmişi",Size=new Size(900,420),
            Font=Font,StartPosition=FormStartPosition.CenterParent };
        ApplicationBranding.Apply(form);
        form.Controls.Add(Table(rows,("Başlangıç",r=>r.StartDate),("Bitiş (hariç)",r=>r.EndDateExclusive),
            ("Neden",r=>r.Reason),("Kaldırıldığı gün",r=>r.ReleasedOn),("Uzatma (gün)",r=>r.ExtensionDays)));
        form.ShowDialog(this);
    }
}
