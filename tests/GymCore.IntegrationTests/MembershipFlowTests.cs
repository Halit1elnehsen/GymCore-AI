using GymCore.Application.Abstractions;
using GymCore.Application.Memberships;
using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;
using GymCore.Domain.Common;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class MembershipFlowTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Fact]
    public async Task AdjacentRenewalAllowed()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();

            var first = await service.SellAsync(data.MemberId, data.PlanId, Today, CancellationToken.None);
            var next = await service.SellAsync(data.MemberId, data.PlanId, first.EndDateExclusive, CancellationToken.None);

            Assert.Equal(new DateOnly(2027, 1, 10), first.EndDateExclusive);
            Assert.Equal(new DateOnly(2027, 1, 9), first.LastValidDay);
            Assert.Equal(first.EndDateExclusive, next.StartDate);
            Assert.Equal(new DateOnly(2027, 2, 9), next.EndDateExclusive);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task OverlappingSaleRejected()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var first = await service.SellAsync(data.MemberId, data.PlanId, Today, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DomainException>(() => service.SellAsync(
                data.MemberId, data.PlanId, first.EndDateExclusive.AddDays(-1), CancellationToken.None));

            Assert.Equal("membership.overlap", error.MessageKey);
            Assert.Single(await service.ListAsync(data.MemberId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task InactivePlanOrMemberRejected()
    {
        var inactiveMemberData = await CreateMemberAndPlanAsync();
        var inactivePlanData = await CreateMemberAndPlanAsync();
        try
        {
            await using (var db = fixture.CreateContext())
            {
                var member = await db.Members.SingleAsync(item => item.Id == inactiveMemberData.MemberId);
                var plan = await db.MembershipPlans.SingleAsync(item => item.Id == inactivePlanData.PlanId);
                member.Deactivate();
                plan.Deactivate();
                await db.SaveChangesAsync();
            }

            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();

            var memberError = await Assert.ThrowsAsync<DomainException>(() => service.SellAsync(
                inactiveMemberData.MemberId, inactiveMemberData.PlanId, Today, CancellationToken.None));
            Assert.Equal("membership.member_inactive", memberError.MessageKey);

            var planError = await Assert.ThrowsAsync<DomainException>(() => service.SellAsync(
                inactivePlanData.MemberId, inactivePlanData.PlanId, Today, CancellationToken.None));
            Assert.Equal("membership.plan_inactive", planError.MessageKey);
        }
        finally
        {
            await DeleteDataAsync(inactiveMemberData);
            await DeleteDataAsync(inactivePlanData);
        }
    }

    [Fact]
    public async Task PlanEditPreservesSnapshot()
    {
        var data = await CreateMemberAndPlanAsync(price: 1000m, duration: 30);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var memberships = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var plans = scope.ServiceProvider.GetRequiredService<PlanService>();

            var sold = await memberships.SellAsync(data.MemberId, data.PlanId, Today, CancellationToken.None);
            await plans.UpdateAsync(data.PlanId, new PlanInput("Dönüştürülmüş Paket", 60, 1500m), CancellationToken.None);
            var unchanged = await memberships.GetAsync(sold.Id, CancellationToken.None);

            Assert.StartsWith("Aylık Test Paketi", unchanged!.PlanName, StringComparison.Ordinal);
            Assert.Equal(1000m, unchanged.AgreedPrice);
            Assert.Equal(30, unchanged.EndDateExclusive.DayNumber - unchanged.StartDate.DayNumber);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task FutureUnusedCanCancel()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var sold = await service.SellAsync(data.MemberId, data.PlanId, Today.AddDays(5), CancellationToken.None);

            await service.CancelAsync(sold.Id, CancellationToken.None);
            var cancelled = await service.GetAsync(sold.Id, CancellationToken.None);

            Assert.Equal("Cancelled", cancelled!.Status);
            Assert.Equal(1000m, cancelled.Balance);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task StartedMembershipCannotCancel()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var sold = await service.SellAsync(data.MemberId, data.PlanId, Today, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CancelAsync(sold.Id, CancellationToken.None));

            Assert.Equal("membership.already_started", error.MessageKey);
            Assert.Equal("Active", (await service.GetAsync(sold.Id, CancellationToken.None))!.Status);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task PastMembershipCannotBeSold()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.SellAsync(
                data.MemberId, data.PlanId, Today.AddDays(-1), CancellationToken.None));

            Assert.Equal("membership.start_in_past", error.MessageKey);
            Assert.Empty(await service.ListAsync(data.MemberId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task MembershipWithPaymentCannotCancel()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            var membership = Membership.Create(data.MemberId, data.PlanId, data.PlanName, 30, 1000m, Today.AddDays(5), UtcNow);
            await using (var db = fixture.CreateContext())
            {
                db.Memberships.Add(membership);
                await db.SaveChangesAsync();
                db.Payments.Add(Payment.Create(membership.Id, 1m, PaymentMethod.Cash, UtcNow));
                await db.SaveChangesAsync();
            }

            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CancelAsync(membership.Id, CancellationToken.None));

            Assert.Equal("membership.has_payments", error.MessageKey);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task MembershipWithVisitCannotCancel()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            var membership = Membership.Create(data.MemberId, data.PlanId, data.PlanName, 30, 1000m, Today.AddDays(5), UtcNow);
            await using (var db = fixture.CreateContext())
            {
                db.Memberships.Add(membership);
                await db.SaveChangesAsync();
                db.CheckIns.Add(CheckIn.Create(membership.Id, UtcNow));
                await db.SaveChangesAsync();
            }

            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CancelAsync(membership.Id, CancellationToken.None));

            Assert.Equal("membership.has_visits", error.MessageKey);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task RenewalSuggestionUsesMaxTodayAndEnd()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using (var db = fixture.CreateContext())
            {
                var old = Membership.Create(data.MemberId, data.PlanId, data.PlanName, 30, 1000m, Today.AddDays(-60), UtcNow);
                var future = Membership.Create(data.MemberId, data.PlanId, data.PlanName, 30, 1000m, Today.AddDays(10), UtcNow);
                var cancelled = Membership.Create(data.MemberId, data.PlanId, data.PlanName, 30, 1000m, Today.AddDays(50), UtcNow);
                cancelled.Cancel(UtcNow);
                db.Memberships.AddRange(old, future, cancelled);
                await db.SaveChangesAsync();
            }

            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MembershipService>();

            var suggestion = await service.GetRenewalSuggestionAsync(data.MemberId, CancellationToken.None);

            Assert.Equal(Today.AddDays(40), suggestion);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task ConcurrentOverlappingSalesOnlyOneSucceeds()
    {
        var data = await CreateMemberAndPlanAsync();
        try
        {
            await using var provider1 = CreateProvider();
            await using var provider2 = CreateProvider();
            await using var scope1 = provider1.CreateAsyncScope();
            await using var scope2 = provider2.CreateAsyncScope();
            var service1 = scope1.ServiceProvider.GetRequiredService<MembershipService>();
            var service2 = scope2.ServiceProvider.GetRequiredService<MembershipService>();

            var attempts = await Task.WhenAll(
                CaptureAsync(() => service1.SellAsync(data.MemberId, data.PlanId, Today, CancellationToken.None)),
                CaptureAsync(() => service2.SellAsync(data.MemberId, data.PlanId, Today, CancellationToken.None)));

            Assert.Single(attempts.OfType<MembershipDto>());
            var failure = Assert.Single(attempts.OfType<DomainException>());
            Assert.Equal("membership.overlap", failure.MessageKey);
            await using var verify = fixture.CreateContext();
            Assert.Single(await verify.Memberships.Where(item => item.MemberId == data.MemberId && item.CancelledAt == null).ToListAsync());
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    private ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection().AddGymCoreInfrastructure(fixture.ConnectionString);
        services.AddSingleton<IClock>(new FixedClock(UtcNow, Today));
        services.AddScoped<MembershipService>();
        services.AddScoped<PlanService>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private async Task<TestData> CreateMemberAndPlanAsync(decimal price = 1000m, int duration = 30)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var member = Member.Create($"Membership Member {suffix}", null, null, UtcNow);
        var plan = MembershipPlan.Create($"Aylık Test Paketi {suffix}", duration, price, UtcNow);
        await using var db = fixture.CreateContext();
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();
        return new TestData(member.Id, plan.Id, plan.Name);
    }

    private async Task DeleteDataAsync(TestData data)
    {
        await using var db = fixture.CreateContext();
        var memberships = await db.Memberships.Where(item => item.MemberId == data.MemberId).ToListAsync();
        var membershipIds = memberships.Select(item => item.Id).ToArray();
        db.CheckIns.RemoveRange(await db.CheckIns.Where(item => membershipIds.Contains(item.MembershipId)).ToListAsync());
        db.Payments.RemoveRange(await db.Payments.Where(item => membershipIds.Contains(item.MembershipId)).ToListAsync());
        db.Memberships.RemoveRange(memberships);
        db.Members.RemoveRange(await db.Members.Where(item => item.Id == data.MemberId).ToListAsync());
        db.MembershipPlans.RemoveRange(await db.MembershipPlans.Where(item => item.Id == data.PlanId).ToListAsync());
        await db.SaveChangesAsync();
    }

    private static async Task<object> CaptureAsync(Func<Task<MembershipDto>> action)
    {
        try { return await action(); }
        catch (DomainException error) { return error; }
    }

    private sealed record TestData(long MemberId, long PlanId, string PlanName);

    private sealed class FixedClock(DateTimeOffset utcNow, DateOnly today) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today { get; } = today;
    }
}
