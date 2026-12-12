using GymCore.Application.Abstractions;
using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Domain.Common;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class AttendanceFlowTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset InitialUtcNow = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Fact]
    public async Task ValidMembershipAllowsCheckInEvenWithDebt()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            await using (var db = fixture.CreateContext())
            {
                db.Payments.Add(Payment.Create(data.MembershipId, 100m, PaymentMethod.Cash, InitialUtcNow));
                await db.SaveChangesAsync();
            }

            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AttendanceService>();

            var visit = await service.CheckInAsync(data.MemberId, CancellationToken.None);

            Assert.Equal(data.MemberId, visit.MemberId);
            Assert.Null(visit.CheckOutAt);
            Assert.Single(await service.ListAsync(data.MemberId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task ExpiredMembershipDeniesCheckIn()
    {
        var data = await CreateMemberWithMembershipAsync(start: Today.AddDays(-60), duration: 30);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AttendanceService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CheckInAsync(data.MemberId, CancellationToken.None));

            Assert.Equal("attendance.membership_required", error.MessageKey);
            Assert.Empty(await service.ListAsync(data.MemberId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task InactiveMemberDeniesCheckIn()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            await using (var db = fixture.CreateContext())
            {
                (await db.Members.SingleAsync(member => member.Id == data.MemberId)).Deactivate();
                await db.SaveChangesAsync();
            }

            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AttendanceService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CheckInAsync(data.MemberId, CancellationToken.None));

            Assert.Equal("attendance.member_inactive", error.MessageKey);
            Assert.Empty(await service.ListAsync(data.MemberId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task DuplicateOpenVisitDenied()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AttendanceService>();
            await service.CheckInAsync(data.MemberId, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CheckInAsync(data.MemberId, CancellationToken.None));

            Assert.Equal("attendance.open_visit", error.MessageKey);
            Assert.Single(await service.ListAsync(data.MemberId, CancellationToken.None), visit => visit.CheckOutAt is null);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task ConcurrentCheckInOnlyOneOpenAcrossTwoContexts()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var firstScope = provider.CreateAsyncScope();
            await using var secondScope = provider.CreateAsyncScope();
            var firstService = firstScope.ServiceProvider.GetRequiredService<AttendanceService>();
            var secondService = secondScope.ServiceProvider.GetRequiredService<AttendanceService>();

            var results = await Task.WhenAll(
                CheckInOutcomeAsync(firstService, data.MemberId),
                CheckInOutcomeAsync(secondService, data.MemberId));

            Assert.Equal(1, results.Count(success => success));
            await using var verify = fixture.CreateContext();
            Assert.Single(await verify.CheckIns.Where(visit => visit.CheckOutAt == null).ToListAsync());
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task CheckOutAfterMembershipExpiryAllowed()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            var clock = new TestClock(InitialUtcNow);
            await using var provider = CreateProvider(clock);
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AttendanceService>();
            var opened = await service.CheckInAsync(data.MemberId, CancellationToken.None);
            clock.Advance(TimeSpan.FromDays(30));

            var closed = await service.CheckOutAsync(data.MemberId, CancellationToken.None);

            Assert.Equal(opened.Id, closed.Id);
            Assert.NotNull(closed.CheckOutAt);
            Assert.True(closed.CheckOutAt >= closed.CheckInAt);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task CheckOutWithoutOpenVisitRejected()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AttendanceService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.CheckOutAsync(data.MemberId, CancellationToken.None));

            Assert.Equal("attendance.no_open_visit", error.MessageKey);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task MemberDeactivateRequiresCheckout()
    {
        var data = await CreateMemberWithMembershipAsync();
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var attendance = scope.ServiceProvider.GetRequiredService<AttendanceService>();
            var members = scope.ServiceProvider.GetRequiredService<MemberService>();
            await attendance.CheckInAsync(data.MemberId, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DomainException>(() => members.DeactivateAsync(data.MemberId, CancellationToken.None));

            Assert.Equal("member.open_visit", error.MessageKey);
            await using var verify = fixture.CreateContext();
            Assert.True((await verify.Members.SingleAsync(member => member.Id == data.MemberId)).IsActive);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    private static async Task<bool> CheckInOutcomeAsync(AttendanceService service, long memberId)
    {
        try
        {
            await service.CheckInAsync(memberId, CancellationToken.None);
            return true;
        }
        catch (DomainException exception) when (exception.MessageKey == "attendance.open_visit")
        {
            return false;
        }
    }

    private ServiceProvider CreateProvider(TestClock? clock = null)
    {
        var services = new ServiceCollection().AddGymCoreInfrastructure(fixture.ConnectionString);
        services.AddSingleton<IClock>(clock ?? new TestClock(InitialUtcNow));
        services.AddScoped<AttendanceService>();
        services.AddScoped<MemberService>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private async Task<TestData> CreateMemberWithMembershipAsync(DateOnly? start = null, int duration = 30)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var member = Member.Create($"Attendance Test Member {suffix}", null, null, InitialUtcNow);
        var plan = MembershipPlan.Create($"Attendance Test Plan {suffix}", duration, 600m, InitialUtcNow);
        await using var db = fixture.CreateContext();
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();
        var membership = Membership.Create(member.Id, plan.Id, plan.Name, duration, plan.Price, start ?? Today, InitialUtcNow);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();
        return new TestData(member.Id, plan.Id, membership.Id);
    }

    private async Task DeleteDataAsync(TestData data)
    {
        await using var db = fixture.CreateContext();
        await db.CheckIns.Where(visit => visit.MembershipId == data.MembershipId).ExecuteDeleteAsync();
        await db.Payments.Where(payment => payment.MembershipId == data.MembershipId).ExecuteDeleteAsync();
        await db.Memberships.Where(membership => membership.Id == data.MembershipId).ExecuteDeleteAsync();
        await db.Members.Where(member => member.Id == data.MemberId).ExecuteDeleteAsync();
        await db.MembershipPlans.Where(plan => plan.Id == data.PlanId).ExecuteDeleteAsync();
    }

    private sealed record TestData(long MemberId, long PlanId, long MembershipId);

    private sealed class TestClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; private set; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.UtcDateTime);
        public void Advance(TimeSpan value) => UtcNow = UtcNow.Add(value);
    }
}
