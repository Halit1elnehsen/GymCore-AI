using GymCore.Application.Abstractions;
using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;

namespace GymCore.Application.Demo;

public sealed record DemoSeedResult(int Members, int Plans, int Memberships, int Payments, int Visits);

public static class DemoSeedPolicy
{
    public static void Validate(string requestedDatabase, bool confirmedDemoOnlyData, DemoSeedState actualState)
    {
        ArgumentNullException.ThrowIfNull(actualState);
        if (!confirmedDemoOnlyData)
            throw new InvalidOperationException("Örnek veri için --confirm-demo-only-data onayı gereklidir.");
        if (!string.Equals(requestedDatabase, "gymcore", StringComparison.Ordinal) ||
            !string.Equals(actualState.DatabaseName, "gymcore", StringComparison.Ordinal))
            throw new InvalidOperationException("Örnek veri yalnız gymcore veritabanında kullanılabilir.");
        if (!actualState.IsEmpty)
            throw new InvalidOperationException("Veritabanı boş değil; hiçbir kayıt değiştirilmedi.");
    }
}

public sealed class DemoSeeder(
    IDemoSeedQuery stateQuery,
    IMemberRepository members,
    IPlanRepository plans,
    IMembershipRepository memberships,
    IPaymentRepository payments,
    IAttendanceRepository attendance,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<DemoSeedResult> SeedAsync(string databaseName, bool confirmedDemoOnlyData, CancellationToken ct)
    {
        var state = await stateQuery.GetStateAsync(ct);
        DemoSeedPolicy.Validate(databaseName, confirmedDemoOnlyData, state);

        return await unitOfWork.ExecuteAsync(async token =>
        {
            var now = clock.UtcNow;
            var today = clock.Today;
            var demoMembers = Enumerable.Range(1, 3)
                .Select(i => Member.Create($"Demo Üye {i:00}", null, null, now)).ToArray();
            var demoPlans = new[]
            {
                MembershipPlan.Create("Demo Aylık", 30, 1200m, now),
                MembershipPlan.Create("Demo 30 Gün", 30, 1500m, now),
                MembershipPlan.Create("Demo 90 Gün", 90, 3600m, now)
            };
            foreach (var member in demoMembers) members.Add(member);
            foreach (var plan in demoPlans) plans.Add(plan);
            await unitOfWork.SaveChangesAsync(token);

            var demoMemberships = new[]
            {
                Membership.Create(demoMembers[0].Id, demoPlans[0].Id, demoPlans[0].Name, demoPlans[0].DurationDays, demoPlans[0].Price, today.AddDays(-5), now),
                Membership.Create(demoMembers[1].Id, demoPlans[1].Id, demoPlans[1].Name, demoPlans[1].DurationDays, demoPlans[1].Price, today.AddDays(-23), now),
                Membership.Create(demoMembers[2].Id, demoPlans[2].Id, demoPlans[2].Name, demoPlans[2].DurationDays, demoPlans[2].Price, today.AddDays(3), now)
            };
            foreach (var membership in demoMemberships) memberships.Add(membership);
            await unitOfWork.SaveChangesAsync(token);

            payments.Add(Payment.Create(demoMemberships[0].Id, 800m, PaymentMethod.Cash, now));
            payments.Add(Payment.Create(demoMemberships[1].Id, 1500m, PaymentMethod.Card, now));
            var visit = CheckIn.Create(demoMemberships[0].Id, now.AddMinutes(-45));
            visit.Close(now.AddMinutes(-20));
            attendance.Add(visit);
            await unitOfWork.SaveChangesAsync(token);
            return new DemoSeedResult(3, 3, 3, 2, 1);
        }, ct);
    }
}
