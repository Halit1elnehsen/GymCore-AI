using GymCore.Application.Abstractions;
using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;

namespace GymCore.Application.Demo;

public sealed record PresentationDemoSeedResult(bool Created, DemoSeedState State);

public static class PresentationDemoPolicy
{
    public const string DatabaseName = "gymcore_demo";
    public const string SeedVersion = "gymcore-ai:synthetic-presentation:v1";

    public static bool RequiresSeed(string requestedDatabase, bool confirmed, PresentationDemoState actual)
    {
        ArgumentNullException.ThrowIfNull(actual);
        if (!confirmed || requestedDatabase != DatabaseName || actual.Tables.DatabaseName != DatabaseName)
            throw new InvalidOperationException("Sunum verisi yalnız açıkça onaylanmış gymcore_demo hedefinde hazırlanabilir.");
        if (actual.SeedVersion == SeedVersion) return false;
        if (actual.SeedVersion is not null || !actual.Tables.IsEmpty)
            throw new InvalidOperationException("Demo şeması boş değil veya başka bir seed sürümü içeriyor; hiçbir kayıt değiştirilmedi.");
        return true;
    }
}

public sealed class PresentationDemoSeeder(
    IPresentationDemoState state,
    IMemberRepository members,
    IPlanRepository plans,
    IMembershipRepository memberships,
    IPaymentRepository payments,
    IAttendanceRepository attendance,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public Task<PresentationDemoSeedResult> SeedAsync(string databaseName, bool confirmed, CancellationToken ct)
    {
        if (!confirmed || databaseName != PresentationDemoPolicy.DatabaseName)
            throw new InvalidOperationException("Sunum verisi yalnız açıkça onaylanmış gymcore_demo hedefinde hazırlanabilir.");
        return unitOfWork.ExecuteAsync(async token =>
        {
            var before = await state.AcquireAsync(token);
            if (!PresentationDemoPolicy.RequiresSeed(databaseName, confirmed, before))
                return new PresentationDemoSeedResult(false, before.Tables);
            var now = clock.UtcNow;
            var today = clock.Today;
            var blueprint = PresentationDemoBlueprint.Create(today, now);
            var people = blueprint.Members.Select(input => Member.Create(input.FullName, input.Phone, input.Email, now)).ToArray();
            var packages = blueprint.Plans.Select(input => MembershipPlan.Create(input.Name, input.DurationDays, input.Price, now)).ToArray();
            foreach (var person in people) members.Add(person);
            foreach (var package in packages) plans.Add(package);
            await unitOfWork.SaveChangesAsync(token);
            var sales = blueprint.Memberships.Select(input =>
            {
                var package = packages[input.PlanIndex];
                var createdAt = now.AddDays(Math.Min(0, input.StartDate.DayNumber - today.DayNumber));
                return Membership.Create(people[input.MemberIndex].Id, package.Id, package.Name,
                    package.DurationDays, package.Price, input.StartDate, createdAt);
            }).ToArray();
            foreach (var sale in sales) memberships.Add(sale);
            await unitOfWork.SaveChangesAsync(token);
            foreach (var receipt in blueprint.Payments)
                payments.Add(Payment.Create(sales[receipt.MembershipIndex].Id, receipt.Amount, receipt.Method, receipt.PaidAt));
            foreach (var entry in blueprint.Visits)
            {
                var visit = CheckIn.Create(sales[entry.MembershipIndex].Id, entry.CheckInAt);
                if (entry.CheckOutAt is { } exit) visit.Close(exit);
                attendance.Add(visit);
            }
            await unitOfWork.SaveChangesAsync(token);
            await state.MarkInitializedAsync(token);
            return new PresentationDemoSeedResult(true, (await state.AcquireAsync(token)).Tables);
        }, ct);
    }
}
