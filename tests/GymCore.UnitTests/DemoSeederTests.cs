using GymCore.Application.Abstractions;
using GymCore.Application.Demo;
using GymCore.Application.Attendance;
using GymCore.Application.Memberships;
using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;
using System.Reflection;

namespace GymCore.UnitTests;

public sealed class DemoSeederTests
{
    [Fact]
    public void RequiresExplicitDemoOnlyConfirmation()
    {
        Assert.Throws<InvalidOperationException>(() => DemoSeedPolicy.Validate("gymcore", false, Empty("gymcore")));
    }

    [Theory]
    [InlineData("gymcore_test", "gymcore_test")]
    [InlineData("gymcore", "gymcore_test")]
    [InlineData("other", "gymcore")]
    public void RefusesAnyDatabaseOtherThanActualGymCore(string requested, string actual)
    {
        Assert.Throws<InvalidOperationException>(() => DemoSeedPolicy.Validate(requested, true, Empty(actual)));
    }

    [Theory]
    [InlineData(1, 0, 0, 0, 0)]
    [InlineData(0, 1, 0, 0, 0)]
    [InlineData(0, 0, 1, 0, 0)]
    [InlineData(0, 0, 0, 1, 0)]
    [InlineData(0, 0, 0, 0, 1)]
    public void RefusesNonEmptyDatabaseWithoutDeletingAnything(long members, long plans, long memberships, long payments, long visits)
    {
        Assert.Throws<InvalidOperationException>(() => DemoSeedPolicy.Validate("gymcore", true,
            new DemoSeedState("gymcore", members, plans, memberships, payments, visits)));
    }

    [Fact]
    public void AllowsOnlyConfirmedEmptyGymCoreDatabase()
    {
        DemoSeedPolicy.Validate("gymcore", true, Empty("gymcore"));
    }

    [Fact]
    public async Task SeedCreatesSyntheticCurrentRelativeScenario()
    {
        var state = new FakeState();
        var members = new FakeMembers();
        var plans = new FakePlans();
        var memberships = new FakeMemberships();
        var payments = new FakePayments();
        var attendance = new FakeAttendance();
        var clock = new FixedClock(new DateOnly(2026, 12, 13));
        var seeder = new DemoSeeder(state, members, plans, memberships, payments, attendance, new FakeUnitOfWork(), clock);

        var result = await seeder.SeedAsync("gymcore", true, CancellationToken.None);

        Assert.Equal(new DemoSeedResult(3, 3, 3, 2, 1), result);
        Assert.All(members.Items, member => { Assert.StartsWith("Demo Üye", member.FullName); Assert.Null(member.Phone); Assert.Null(member.Email); });
        Assert.Equal(clock.Today, memberships.Items[0].StartDate);
        Assert.Equal(clock.Today, memberships.Items[1].StartDate);
        Assert.Equal(7, plans.Items[1].DurationDays);
        Assert.Equal(clock.Today.AddDays(7), memberships.Items[1].EndDateExclusive);
        Assert.Equal(clock.Today.AddDays(3), memberships.Items[2].StartDate);
        Assert.Equal(800m, payments.Items[0].Amount);
        var visit = Assert.Single(attendance.Items);
        Assert.Equal(clock.UtcNow, visit.CheckInAt);
        Assert.True(visit.CheckOutAt >= visit.CheckInAt);
    }

    private static DemoSeedState Empty(string database) => new(database, 0, 0, 0, 0, 0);

    private sealed class FakeState : IDemoSeedQuery
    {
        public Task<DemoSeedState> GetStateAsync(CancellationToken ct) => Task.FromResult(Empty("gymcore"));
    }

    private sealed class FakeMembers : IMemberRepository
    {
        public List<Member> Items { get; } = [];
        public void Add(Member member) { SetId(member, Items.Count + 1); Items.Add(member); }
        public Task<Member?> GetAsync(long id, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<Member>> ListAsync(string? search, CancellationToken ct) => Task.FromResult<IReadOnlyList<Member>>(Items);
        public Task<bool> HasHistoryAsync(long memberId, CancellationToken ct) => Task.FromResult(false);
        public void Remove(Member member) => Items.Remove(member);
    }

    private sealed class FakePlans : IPlanRepository
    {
        public List<MembershipPlan> Items { get; } = [];
        public void Add(MembershipPlan plan) { SetId(plan, Items.Count + 1); Items.Add(plan); }
        public Task<MembershipPlan?> GetAsync(long id, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<MembershipPlan>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MembershipPlan>>(Items);
        public Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken ct) => Task.FromResult(Items.Any(x => x.Name == name));
        public Task<bool> HasHistoryAsync(long planId, CancellationToken ct) => Task.FromResult(false);
        public void Remove(MembershipPlan plan) => Items.Remove(plan);
    }

    private sealed class FakeMemberships : IMembershipRepository
    {
        public List<Membership> Items { get; } = [];
        public void Add(Membership membership) { SetId(membership, Items.Count + 1); Items.Add(membership); }
        public Task<Membership?> GetAsync(long id, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<Membership>> ListByMemberAsync(long memberId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Membership>>(Items.Where(x => x.MemberId == memberId).ToArray());
        public Task<IReadOnlyList<MembershipDto>> ListDtosAsync(long? memberId, CancellationToken ct) => Task.FromResult<IReadOnlyList<MembershipDto>>([]);
        public Task<MembershipDto?> GetDtoAsync(long id, CancellationToken ct) => Task.FromResult<MembershipDto?>(null);
        public Task<long?> GetMemberIdAsync(long membershipId, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(x => x.Id == membershipId)?.MemberId);
    }

    private sealed class FakePayments : IPaymentRepository
    {
        public List<Payment> Items { get; } = [];
        public void Add(Payment payment) => Items.Add(payment);
        public Task<decimal> SumAsync(long membershipId, CancellationToken ct) => Task.FromResult(Items.Where(x => x.MembershipId == membershipId).Sum(x => x.Amount));
        public Task<bool> HasPaymentsAsync(long membershipId, CancellationToken ct) => Task.FromResult(Items.Any(x => x.MembershipId == membershipId));
        public Task<IReadOnlyList<Payment>> ListAsync(long membershipId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Payment>>(Items);
    }

    private sealed class FakeAttendance : IAttendanceRepository
    {
        public List<CheckIn> Items { get; } = [];
        public void Add(CheckIn checkIn) => Items.Add(checkIn);
        public Task<CheckIn?> FindOpenByMemberAsync(long memberId, CancellationToken ct) => Task.FromResult<CheckIn?>(null);
        public Task<bool> HasVisitsAsync(long membershipId, CancellationToken ct) => Task.FromResult(Items.Any(x => x.MembershipId == membershipId));
        public Task<IReadOnlyList<VisitDto>> ListDtosAsync(long? memberId, CancellationToken ct) => Task.FromResult<IReadOnlyList<VisitDto>>([]);
        public Task<VisitDto?> GetDtoAsync(long visitId, CancellationToken ct) => Task.FromResult<VisitDto?>(null);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct) => operation(ct);
        public Task<int> SaveChangesAsync(CancellationToken ct) => Task.FromResult(0);
        public Task LockMemberAsync(long memberId, CancellationToken ct) => Task.CompletedTask;
        public Task LockPlanAsync(long planId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FixedClock(DateOnly today) : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
        public DateOnly Today { get; } = today;
    }

    private static void SetId(object entity, long value) => typeof(Member).Assembly
        .GetType(entity.GetType().FullName!)!.GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)!
        .SetValue(entity, value);
}
