using GymCore.Application.Abstractions;
using GymCore.Application.Dashboard;
using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class DashboardQueryTests(PostgresFixture fixture)
{
    private static readonly DateOnly Today = new(2026, 12, 11);
    private static readonly DateTimeOffset NoonUtc = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task EmptyDatabaseReturnsZerosAndSixZeroMonths()
    {
        var query = new EfStatisticsQuery(fixture.CreateContext());
        var dashboard = await query.GetDashboardAsync(Today, CancellationToken.None);

        Assert.Equal(0, dashboard.ActiveMemberCount);
        Assert.Equal(0, dashboard.ExpiringCount);
        Assert.Equal(0m, dashboard.MonthlyCollections);
        Assert.Equal(0, dashboard.TodayVisits);
        Assert.Equal(6, dashboard.MonthlySeries.Count);
        Assert.All(dashboard.MonthlySeries, month => Assert.Equal(0m, month.Amount));
        Assert.Empty(dashboard.ExpiringMemberships);
        Assert.Empty(dashboard.RecentMemberships);
        Assert.Equal(7, dashboard.WeeklyVisits.Count);
        Assert.All(dashboard.WeeklyVisits, day => Assert.Equal(0, day.Count));
        Assert.Empty(dashboard.RecentVisits);
        Assert.Equal(0, dashboard.PeakVisitWindow.TotalVisits);
    }

    [Fact]
    public async Task ActiveCountIsDistinctAndExcludesInactiveFutureAndExpiredMembers()
    {
        var active = await CreateMemberAsync("Active", active: true, start: Today.AddDays(-1), duration: 20);
        var inactive = await CreateMemberAsync("Inactive", active: false, start: Today.AddDays(-1), duration: 20);
        var future = await CreateMemberAsync("Future", active: true, start: Today.AddDays(1), duration: 20);
        var expired = await CreateMemberAsync("Expired", active: true, start: Today.AddDays(-20), duration: 10);
        try
        {
            var query = new EfStatisticsQuery(fixture.CreateContext());
            var dashboard = await query.GetDashboardAsync(Today, CancellationToken.None);
            Assert.Equal(1, dashboard.ActiveMemberCount);
            Assert.Equal(2, dashboard.MembershipStatuses.Single(status => status.Status == "Active").Count);
        }
        finally
        {
            await DeleteAsync(active, inactive, future, expired);
        }
    }

    [Fact]
    public async Task ExpiringWindowIncludesLastValidDayTodayPlusSix()
    {
        var expiring = await CreateMemberAsync("ExpirePlus6", active: true, start: Today, duration: 7);
        var outside = await CreateMemberAsync("ExpirePlus7", active: true, start: Today, duration: 8);
        try
        {
            var dashboard = await new EfStatisticsQuery(fixture.CreateContext()).GetDashboardAsync(Today, CancellationToken.None);
            Assert.Equal(1, dashboard.ExpiringCount);
            Assert.Equal(expiring.MembershipId, Assert.Single(dashboard.ExpiringMemberships).Id);
        }
        finally
        {
            await DeleteAsync(expiring, outside);
        }
    }

    [Fact]
    public async Task CollectionsUsePaymentDateNotMembershipSaleDate()
    {
        var sample = await CreateMemberAsync("PaymentDate", active: true, start: Today, duration: 30);
        try
        {
            await AddPaymentAsync(sample.MembershipId, 100m, new DateTimeOffset(2026, 11, 30, 23, 0, 0, TimeSpan.FromHours(3)));
            await AddPaymentAsync(sample.MembershipId, 400m, new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.FromHours(3)));

            var dashboard = await new EfStatisticsQuery(fixture.CreateContext()).GetDashboardAsync(Today, CancellationToken.None);
            Assert.Equal(400m, dashboard.MonthlyCollections);
            Assert.Equal(400m, dashboard.MonthlySeries.Single(month => month.MonthStart == new DateOnly(2026, 12, 1)).Amount);
            Assert.Equal(100m, dashboard.MonthlySeries.Single(month => month.MonthStart == new DateOnly(2026, 11, 1)).Amount);
        }
        finally
        {
            await DeleteAsync(sample);
        }
    }

    [Fact]
    public async Task VisitsCountSeparateVisitsAndUsesIstanbulDayBoundary()
    {
        var sample = await CreateMemberAsync("VisitDates", active: true, start: Today, duration: 30);
        try
        {
            await AddVisitAsync(sample.MembershipId, new DateTimeOffset(2026, 12, 10, 21, 1, 0, TimeSpan.Zero));
            await AddVisitAsync(sample.MembershipId, new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.FromHours(3)));

            var dashboard = await new EfStatisticsQuery(fixture.CreateContext()).GetDashboardAsync(Today, CancellationToken.None);
            Assert.Equal(2, dashboard.TodayVisits);
            Assert.Contains(dashboard.WeeklyVisits, day => day.Date == Today && day.Count >= 2);
            Assert.Contains(dashboard.RecentVisits, visit => visit.MemberName.StartsWith("VisitDates ", StringComparison.Ordinal));
        }
        finally
        {
            await DeleteAsync(sample);
        }
    }

    [Fact]
    public async Task AnalysisUsesSelectedRangeAndContainsNoPersonalData()
    {
        var sample = await CreateMemberAsync("Private Test Name", active: true, start: Today.AddDays(-2), duration: 20);
        try
        {
            await AddPaymentAsync(sample.MembershipId, 80m, new DateTimeOffset(2026, 12, 10, 20, 59, 0, TimeSpan.Zero));
            await AddPaymentAsync(sample.MembershipId, 120m, new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.FromHours(3)));
            await AddVisitAsync(sample.MembershipId, new DateTimeOffset(2026, 12, 11, 11, 0, 0, TimeSpan.FromHours(3)));

            var metrics = await new EfStatisticsQuery(fixture.CreateContext())
                .GetMetricsAsync(Today, Today, Today, CancellationToken.None);

            Assert.Equal(Today, metrics.From);
            Assert.Equal(Today, metrics.ToInclusive);
            Assert.Equal(120m, metrics.CollectionsInRangeTry);
            Assert.Equal(1, metrics.VisitsInRange);
            Assert.Equal(1, metrics.NewMembershipsInRange);
            Assert.Equal(1, metrics.ActiveMemberCountToday);
            Assert.Equal(sample.Membership.AgreedPrice - 200m, metrics.OutstandingBalanceTodayTry);
            Assert.DoesNotContain("Private Test Name", System.Text.Json.JsonSerializer.Serialize(metrics));
        }
        finally
        {
            await DeleteAsync(sample);
        }
    }

    private async Task<Sample> CreateMemberAsync(string name, bool active, DateOnly start, int duration)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var now = NoonUtc;
        var member = Member.Create($"{name} {suffix}", null, null, now);
        if (!active) member.Deactivate();
        var plan = MembershipPlan.Create($"{name} {suffix}", duration, 500m, now);
        await using var db = fixture.CreateContext();
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();
        var membership = Membership.Create(member.Id, plan.Id, plan.Name, duration, 500m, start, now);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();
        return new Sample(member.Id, plan.Id, membership.Id, membership);
    }

    private async Task AddPaymentAsync(long membershipId, decimal amount, DateTimeOffset paidAt)
    {
        await using var db = fixture.CreateContext();
        db.Payments.Add(Payment.Create(membershipId, amount, PaymentMethod.Cash, paidAt));
        await db.SaveChangesAsync();
    }

    private async Task AddVisitAsync(long membershipId, DateTimeOffset checkInAt)
    {
        await using var db = fixture.CreateContext();
        var visit = CheckIn.Create(membershipId, checkInAt);
        visit.Close(checkInAt.AddMinutes(30));
        db.CheckIns.Add(visit);
        await db.SaveChangesAsync();
    }

    private async Task DeleteAsync(params Sample[] samples)
    {
        await using var db = fixture.CreateContext();
        var membershipIds = samples.Select(sample => sample.MembershipId).ToArray();
        db.CheckIns.RemoveRange(await db.CheckIns.Where(row => membershipIds.Contains(row.MembershipId)).ToListAsync());
        db.Payments.RemoveRange(await db.Payments.Where(row => membershipIds.Contains(row.MembershipId)).ToListAsync());
        db.Memberships.RemoveRange(await db.Memberships.Where(row => membershipIds.Contains(row.Id)).ToListAsync());
        db.MembershipPlans.RemoveRange(await db.MembershipPlans.Where(row => samples.Select(sample => sample.PlanId).Contains(row.Id)).ToListAsync());
        db.Members.RemoveRange(await db.Members.Where(row => samples.Select(sample => sample.MemberId).Contains(row.Id)).ToListAsync());
        await db.SaveChangesAsync();
    }

    private sealed record Sample(long MemberId, long PlanId, long MembershipId, Membership Membership);
}
