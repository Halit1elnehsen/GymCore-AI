using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Domain.Payments;

namespace GymCore.Application.Demo;

public sealed record DemoSubscription(int MemberIndex, int PlanIndex, DateOnly StartDate);
public sealed record DemoReceipt(int MembershipIndex, decimal Amount, PaymentMethod Method, DateTimeOffset PaidAt);
public sealed record DemoVisit(int MembershipIndex, DateTimeOffset CheckInAt, DateTimeOffset? CheckOutAt);

public sealed record PresentationDemoBlueprint(
    IReadOnlyList<MemberInput> Members,
    IReadOnlyList<PlanInput> Plans,
    IReadOnlyList<DemoSubscription> Memberships,
    IReadOnlyList<DemoReceipt> Payments,
    IReadOnlyList<DemoVisit> Visits)
{
    public static PresentationDemoBlueprint Create(DateOnly today, DateTimeOffset now)
    {
        var members = Enumerable.Range(1, 15)
            .Select(i => new MemberInput($"Demo Üye {i:00}", null, null)).ToArray();
        PlanInput[] plans = [new("Demo Aylık", 30, 1200m), new("Demo 90 Gün", 90, 3000m), new("Demo Yıllık", 365, 9000m)];
        var subscriptions = new List<DemoSubscription>();
        int[] activeStarts = [-28, -26, -24, -12, -10, -8, -6, -4];
        for (var i = 0; i < activeStarts.Length; i++)
            subscriptions.Add(new(i, 0, today.AddDays(activeStarts[i])));
        subscriptions.AddRange([
            new(8, 0, today.AddDays(-60)), new(9, 0, today.AddDays(-55)),
            new(10, 0, today.AddDays(-50)), new(11, 0, today.AddDays(5)),
            new(12, 1, today.AddDays(-5)), new(13, 2, today.AddDays(-60)),
            new(8, 0, today.AddDays(-2))
        ]);
        var payments = new List<DemoReceipt>();
        for (var i = 0; i < subscriptions.Count; i++)
        {
            if (subscriptions[i].StartDate > today) continue;
            var price = plans[subscriptions[i].PlanIndex].Price;
            var paidAt = now.AddDays(-Math.Min(i, 8));
            if (i == 0)
            {
                payments.Add(new(i, 400m, PaymentMethod.Cash, paidAt.AddMinutes(-1)));
                payments.Add(new(i, price - 400m, PaymentMethod.Card, paidAt));
            }
            else payments.Add(new(i, i % 2 == 0 ? price : price / 2, (PaymentMethod)(i % 3), paidAt));
        }
        var visits = new List<DemoVisit>();
        foreach (var index in Enumerable.Range(0, 8).Concat([12, 13, 14]))
        {
            var daysAgo = index switch { 3 => 0, 12 or 14 => 1, 13 => 3, _ => Math.Min(index, 6) };
            daysAgo = Math.Min(daysAgo, today.DayNumber - subscriptions[index].StartDate.DayNumber);
            var enteredAt = now.AddDays(-daysAgo);
            visits.Add(new(index, enteredAt, index == 3 ? null : daysAgo == 0 ? enteredAt : enteredAt.AddMinutes(45)));
        }
        foreach (var index in new[] { 9, 10 })
        {
            var enteredAt = now.AddDays(subscriptions[index].StartDate.DayNumber - today.DayNumber + 10);
            visits.Add(new(index, enteredAt, enteredAt.AddMinutes(60)));
        }
        return new(members, plans, subscriptions, payments, visits);
    }
}
