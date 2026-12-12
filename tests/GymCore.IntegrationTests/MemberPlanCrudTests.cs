using GymCore.Application.Abstractions;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Common;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class MemberPlanCrudTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateUpdateReadDeleteUnusedMember()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<MemberService>();
        var suffix = Guid.NewGuid().ToString("N");

        var created = await service.CreateAsync(new MemberInput($"  Örnek Üye {suffix}  ", "  +90 555 1234567 ", null), CancellationToken.None);
        var updated = await service.UpdateAsync(created.Id, new MemberInput($"Örnek Üye {suffix}", null, "ada@example.test"), CancellationToken.None);
        var found = await service.ListAsync(suffix, CancellationToken.None);

        Assert.Equal($"Örnek Üye {suffix}", updated.FullName);
        Assert.Null(updated.Phone);
        Assert.Equal("ada@example.test", updated.Email);
        Assert.Contains(found, member => member.Id == created.Id);

        await service.DeleteAsync(created.Id, CancellationToken.None);
        Assert.DoesNotContain(await service.ListAsync(suffix, CancellationToken.None), member => member.Id == created.Id);
    }

    [Fact]
    public async Task CannotDeleteMemberWithHistory()
    {
        var data = await CreateHistoryAsync(openVisit: false);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MemberService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.DeleteAsync(data.Member.Id, CancellationToken.None));

            Assert.Equal("member.has_history", error.MessageKey);
            await using var verify = fixture.CreateContext();
            Assert.NotNull(await verify.Members.SingleOrDefaultAsync(member => member.Id == data.Member.Id));
        }
        finally
        {
            await DeleteHistoryAsync(data);
        }
    }

    [Fact]
    public async Task InactiveMemberWithOpenVisitRejected()
    {
        var data = await CreateHistoryAsync(openVisit: true);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<MemberService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.DeactivateAsync(data.Member.Id, CancellationToken.None));

            Assert.Equal("member.open_visit", error.MessageKey);
            await using var verify = fixture.CreateContext();
            Assert.True((await verify.Members.SingleAsync(member => member.Id == data.Member.Id)).IsActive);
        }
        finally
        {
            await DeleteHistoryAsync(data);
        }
    }

    [Fact]
    public async Task DuplicatePlanNameRejected()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<PlanService>();
        var name = $"Aylık {Guid.NewGuid():N}";
        var created = await service.CreateAsync(new PlanInput(name, 30, 1000m), CancellationToken.None);

        try
        {
            var error = await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(
                new PlanInput(name.ToUpperInvariant(), 30, 1000m), CancellationToken.None));
            Assert.Equal("plan.name.duplicate", error.MessageKey);
        }
        finally
        {
            await service.DeleteAsync(created.Id, CancellationToken.None);
        }
    }

    [Fact]
    public async Task RejectsInvalidEmailAndPrice()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var members = scope.ServiceProvider.GetRequiredService<MemberService>();
        var plans = scope.ServiceProvider.GetRequiredService<PlanService>();

        var emailError = await Assert.ThrowsAsync<DomainException>(() => members.CreateAsync(
            new MemberInput($"Invalid {Guid.NewGuid():N}", null, "bad-email"), CancellationToken.None));
        var priceError = await Assert.ThrowsAsync<DomainException>(() => plans.CreateAsync(
            new PlanInput($"Invalid {Guid.NewGuid():N}", 30, -1m), CancellationToken.None));

        Assert.Equal("member.email.invalid", emailError.MessageKey);
        Assert.Equal("plan.price.invalid", priceError.MessageKey);
    }

    [Fact]
    public async Task PlanWithHistoryCannotDelete()
    {
        var data = await CreateHistoryAsync(openVisit: false);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<PlanService>();

            var error = await Assert.ThrowsAsync<DomainException>(() => service.DeleteAsync(data.Plan.Id, CancellationToken.None));

            Assert.Equal("plan.has_history", error.MessageKey);
            await using var verify = fixture.CreateContext();
            Assert.NotNull(await verify.MembershipPlans.SingleOrDefaultAsync(plan => plan.Id == data.Plan.Id));
        }
        finally
        {
            await DeleteHistoryAsync(data);
        }
    }

    [Fact]
    public async Task DeactivateKeepsHistory()
    {
        var data = await CreateHistoryAsync(openVisit: false);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var members = scope.ServiceProvider.GetRequiredService<MemberService>();
            var plans = scope.ServiceProvider.GetRequiredService<PlanService>();

            await members.DeactivateAsync(data.Member.Id, CancellationToken.None);
            await plans.DeactivateAsync(data.Plan.Id, CancellationToken.None);

            await using var verify = fixture.CreateContext();
            Assert.False((await verify.Members.SingleAsync(member => member.Id == data.Member.Id)).IsActive);
            Assert.False((await verify.MembershipPlans.SingleAsync(plan => plan.Id == data.Plan.Id)).IsActive);
            Assert.NotNull(await verify.Memberships.SingleOrDefaultAsync(membership => membership.Id == data.Membership.Id));
        }
        finally
        {
            await DeleteHistoryAsync(data);
        }
    }

    private ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection().AddGymCoreInfrastructure(fixture.ConnectionString);
        services.AddSingleton<IClock>(new FixedClock(UtcNow));
        services.AddScoped<MemberService>();
        services.AddScoped<PlanService>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private async Task<HistoryData> CreateHistoryAsync(bool openVisit)
    {
        var member = Member.Create($"History Member {Guid.NewGuid():N}", null, null, UtcNow);
        var plan = MembershipPlan.Create($"History Plan {Guid.NewGuid():N}", 30, 100m, UtcNow);
        await using var db = fixture.CreateContext();
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();

        var membership = Membership.Create(member.Id, plan.Id, plan.Name, plan.DurationDays, plan.Price, new DateOnly(2026, 12, 11), UtcNow);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        CheckIn? checkIn = null;
        if (openVisit)
        {
            checkIn = CheckIn.Create(membership.Id, UtcNow);
            db.CheckIns.Add(checkIn);
            await db.SaveChangesAsync();
        }

        return new HistoryData(member, plan, membership, checkIn);
    }

    private async Task DeleteHistoryAsync(HistoryData data)
    {
        await using var db = fixture.CreateContext();
        if (data.CheckIn is not null) db.CheckIns.Remove(data.CheckIn);
        db.Memberships.Remove(data.Membership);
        db.Members.Remove(data.Member);
        db.MembershipPlans.Remove(data.Plan);
        await db.SaveChangesAsync();
    }

    private sealed record HistoryData(Member Member, MembershipPlan Plan, Membership Membership, CheckIn? CheckIn);

    private sealed class FixedClock(DateTimeOffset UtcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = UtcNow;
        public DateOnly Today { get; } = DateOnly.FromDateTime(UtcNow.UtcDateTime);
    }
}
