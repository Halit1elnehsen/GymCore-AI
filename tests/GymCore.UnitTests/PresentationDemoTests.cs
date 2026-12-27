using GymCore.Application.Abstractions;
using GymCore.Application.Demo;
using GymCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.UnitTests;

public sealed class PresentationDemoTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BlueprintContainsExactlyFifteenSyntheticPeopleAndThreePlans()
    {
        var data = PresentationDemoBlueprint.Create(Today, Now);
        Assert.Equal(15, data.Members.Count);
        Assert.Equal(3, data.Plans.Count);
        Assert.Equal(15, data.Members.Select(m => m.FullName).Distinct().Count());
        Assert.All(data.Members, m => { Assert.StartsWith("Demo Üye ", m.FullName); Assert.Null(m.Phone); Assert.Null(m.Email); });
        Assert.All(data.Plans, p => { Assert.True(p.DurationDays > 0); Assert.True(p.Price > 0); });
    }

    [Fact]
    public void RelationshipsDatesAndPaymentAmountsAreConsistent()
    {
        var data = PresentationDemoBlueprint.Create(Today, Now);
        Assert.Equal(15, data.Memberships.Count);
        Assert.Equal(15, data.Payments.Count);
        Assert.Equal(13, data.Visits.Count);
        for (var i = 0; i < data.Memberships.Count; i++)
        {
            var sale = data.Memberships[i];
            Assert.InRange(sale.MemberIndex, 0, 14);
            Assert.InRange(sale.PlanIndex, 0, 2);
            var paid = data.Payments.Where(p => p.MembershipIndex == i).Sum(p => p.Amount);
            Assert.InRange(paid, 0m, data.Plans[sale.PlanIndex].Price);
            if (sale.StartDate > Today) Assert.Equal(0m, paid);
        }
        Assert.All(data.Payments, p => { Assert.InRange(p.MembershipIndex, 0, 14); Assert.True(p.Amount > 0); Assert.True(p.PaidAt <= Now); });
        foreach (var group in data.Memberships.GroupBy(m => m.MemberIndex))
        {
            var ordered = group.OrderBy(m => m.StartDate).ToArray();
            for (var i = 1; i < ordered.Length; i++)
                Assert.True(ordered[i - 1].StartDate.AddDays(data.Plans[ordered[i - 1].PlanIndex].DurationDays) <= ordered[i].StartDate);
        }
        Assert.Equal(18900m, data.Payments.Sum(p => p.Amount));
        Assert.Equal(11, data.Memberships.Count(m => m.StartDate <= Today && m.StartDate.AddDays(data.Plans[m.PlanIndex].DurationDays) > Today));
    }

    [Theory]
    [InlineData(12, 0)]
    [InlineData(21, 1)]
    public void EveryVisitIsAuthorizedByItsMembershipIncludingIstanbulMidnight(int utcHour, int utcMinute)
    {
        var now = new DateTimeOffset(2026, 12, utcHour == 21 ? 21 : 22, utcHour, utcMinute, 0, TimeSpan.Zero);
        var data = PresentationDemoBlueprint.Create(Today, now);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        foreach (var visit in data.Visits)
        {
            var sale = data.Memberships[visit.MembershipIndex];
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(visit.CheckInAt, zone).DateTime);
            Assert.True(sale.StartDate <= date && date < sale.StartDate.AddDays(data.Plans[sale.PlanIndex].DurationDays));
            Assert.True(visit.CheckInAt <= now);
            if (visit.CheckOutAt is { } exit) Assert.True(exit >= visit.CheckInAt && exit <= now);
        }
        Assert.Single(data.Visits, v => v.CheckOutAt is null);
    }

    [Theory]
    [InlineData("gymcore", "gymcore_demo", true)]
    [InlineData("gymcore_demo", "gymcore", true)]
    [InlineData("gymcore_demo", "gymcore_test", true)]
    [InlineData("gymcore_demo", "gymcore_demo", false)]
    public void SeedPolicyRefusesWrongTargetsAndMissingConfirmation(string requested, string actual, bool confirmed)
    {
        Assert.Throws<InvalidOperationException>(() => PresentationDemoPolicy.RequiresSeed(requested, confirmed,
            new(new(actual, 0, 0, 0, 0, 0), null)));
    }

    [Fact]
    public void SeedPolicySkipsOnlyRecognizedCompletedSeedAndRefusesUnmarkedNonemptyData()
    {
        var full = new DemoSeedState("gymcore_demo", 15, 3, 15, 15, 13);
        Assert.False(PresentationDemoPolicy.RequiresSeed("gymcore_demo", true, new(full, PresentationDemoPolicy.SeedVersion)));
        Assert.Throws<InvalidOperationException>(() => PresentationDemoPolicy.RequiresSeed("gymcore_demo", true, new(full, null)));
        Assert.Throws<InvalidOperationException>(() => PresentationDemoPolicy.RequiresSeed("gymcore_demo", true, new(full, "gymcore-ai:other")));
        Assert.True(PresentationDemoPolicy.RequiresSeed("gymcore_demo", true, new(new("gymcore_demo", 0, 0, 0, 0, 0), null)));
    }

    [Theory]
    [InlineData("gymcore")]
    [InlineData("gymcore_test")]
    [InlineData("GYMCORE_DEMO")]
    [InlineData("other")]
    public void DemoEntryPointDoesNotWeakenExistingProductionAndTestGuards(string database)
    {
        var connection = $"Host=localhost;Database={database};Username=unused";
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddGymCoreDemoInfrastructure(connection));
        Assert.Throws<InvalidOperationException>(() => DependencyInjection.ValidateProductionConnectionString("Host=localhost;Database=gymcore_demo"));
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddGymCoreInfrastructure("Host=localhost;Database=gymcore_demo"));
    }

    [Theory]
    [InlineData("Host=localhost;Database=gymcore")]
    [InlineData("Host=localhost;Database=gymcore_test")]
    [InlineData("Host=remote.invalid;Database=gymcore_demo")]
    [InlineData("Host=localhost;Database=gymcore_demo;Search Path=other")]
    [InlineData("Host=localhost;Database=gymcore_demo;Options=-c search_path=other")]
    public async Task DemoLaunchRejectsUnsafeTargetsBeforeOpeningConnection(string setting)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DependencyInjection.ValidatePreparedDemoAsync(setting, CancellationToken.None));
    }
}
