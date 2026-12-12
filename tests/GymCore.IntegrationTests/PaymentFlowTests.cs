using GymCore.Application.Abstractions;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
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
public sealed class PaymentFlowTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Fact]
    public async Task PartialThenFullPaymentKeepsImmutableHistory()
    {
        var data = await CreateMembershipAsync(1000m);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<PaymentService>();

            var first = await service.RecordPaymentAsync(data.MembershipId, 400m, PaymentMethod.Cash, CancellationToken.None);
            Assert.Equal(600m, await service.GetBalanceAsync(data.MembershipId, CancellationToken.None));

            var second = await service.RecordPaymentAsync(data.MembershipId, 600m, PaymentMethod.Card, CancellationToken.None);
            var history = await service.ListAsync(data.MembershipId, CancellationToken.None);

            Assert.Equal(0m, await service.GetBalanceAsync(data.MembershipId, CancellationToken.None));
            Assert.Equal(2, history.Count);
            Assert.Contains(history, item => item.Id == first.Id && item.Amount == 400m && item.Method == PaymentMethod.Cash);
            Assert.Contains(history, item => item.Id == second.Id && item.Amount == 600m && item.Method == PaymentMethod.Card);
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task InvalidPaymentIsRejectedWithoutWriting()
    {
        var data = await CreateMembershipAsync(600m);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<PaymentService>();

            foreach (var amount in new[] { 0m, -1m, 1.001m })
            {
                var error = await Assert.ThrowsAsync<DomainException>(() => service.RecordPaymentAsync(
                    data.MembershipId, amount, PaymentMethod.Cash, CancellationToken.None));
                Assert.Equal("payment.amount.invalid", error.MessageKey);
            }

            var excessError = await Assert.ThrowsAsync<DomainException>(() => service.RecordPaymentAsync(
                data.MembershipId, 600.01m, PaymentMethod.Cash, CancellationToken.None));
            Assert.Equal("payment.exceeds_balance", excessError.MessageKey);

            var methodError = await Assert.ThrowsAsync<DomainException>(() => service.RecordPaymentAsync(
                data.MembershipId, 1m, (PaymentMethod)999, CancellationToken.None));
            Assert.Equal("payment.method.invalid", methodError.MessageKey);
            Assert.Empty(await service.ListAsync(data.MembershipId, CancellationToken.None));
            Assert.Equal(600m, await service.GetBalanceAsync(data.MembershipId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task ExpiredMembershipDebtCanBePaid()
    {
        var data = await CreateMembershipAsync(500m, Today.AddDays(-60), 30);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<PaymentService>();

            var payment = await service.RecordPaymentAsync(data.MembershipId, 200m, PaymentMethod.BankTransfer, CancellationToken.None);

            Assert.Equal(PaymentMethod.BankTransfer, payment.Method);
            Assert.Equal(300m, await service.GetBalanceAsync(data.MembershipId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task CancelledMembershipRejectsPayment()
    {
        var data = await CreateMembershipAsync(500m, Today.AddDays(5), 30);
        try
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var memberships = scope.ServiceProvider.GetRequiredService<MembershipService>();
            var payments = scope.ServiceProvider.GetRequiredService<PaymentService>();
            await memberships.CancelAsync(data.MembershipId, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DomainException>(() => payments.RecordPaymentAsync(
                data.MembershipId, 100m, PaymentMethod.Cash, CancellationToken.None));

            Assert.Equal("payment.membership_cancelled", error.MessageKey);
            Assert.Empty(await payments.ListAsync(data.MembershipId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    [Fact]
    public async Task ConcurrentPaymentsCannotOverpay()
    {
        var data = await CreateMembershipAsync(600m);
        try
        {
            await using var provider = CreateProvider();
            await using var firstScope = provider.CreateAsyncScope();
            await using var secondScope = provider.CreateAsyncScope();
            var firstService = firstScope.ServiceProvider.GetRequiredService<PaymentService>();
            var secondService = secondScope.ServiceProvider.GetRequiredService<PaymentService>();

            var results = await Task.WhenAll(
                RecordOutcomeAsync(firstService, data.MembershipId),
                RecordOutcomeAsync(secondService, data.MembershipId));

            Assert.Equal(1, results.Count(success => success));
            Assert.Equal(200m, await firstService.GetBalanceAsync(data.MembershipId, CancellationToken.None));
            Assert.Single(await firstService.ListAsync(data.MembershipId, CancellationToken.None));
        }
        finally
        {
            await DeleteDataAsync(data);
        }
    }

    private static async Task<bool> RecordOutcomeAsync(PaymentService service, long membershipId)
    {
        try
        {
            await service.RecordPaymentAsync(membershipId, 400m, PaymentMethod.Cash, CancellationToken.None);
            return true;
        }
        catch (DomainException exception) when (exception.MessageKey == "payment.exceeds_balance")
        {
            return false;
        }
    }

    private ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection().AddGymCoreInfrastructure(fixture.ConnectionString);
        services.AddSingleton<IClock>(new FixedClock(UtcNow));
        services.AddScoped<MembershipService>();
        services.AddScoped<PaymentService>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private async Task<TestData> CreateMembershipAsync(decimal price, DateOnly? start = null, int duration = 30)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var member = Member.Create($"Payment Test Member {suffix}", null, null, UtcNow);
        var plan = MembershipPlan.Create($"Payment Test Plan {suffix}", duration, price, UtcNow);
        await using var db = fixture.CreateContext();
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();

        var membership = Membership.Create(member.Id, plan.Id, plan.Name, duration, price, start ?? Today, UtcNow);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();
        return new TestData(member.Id, plan.Id, membership.Id);
    }

    private async Task DeleteDataAsync(TestData data)
    {
        await using var db = fixture.CreateContext();
        await db.Payments.Where(payment => payment.MembershipId == data.MembershipId).ExecuteDeleteAsync();
        await db.Memberships.Where(membership => membership.Id == data.MembershipId).ExecuteDeleteAsync();
        await db.Members.Where(member => member.Id == data.MemberId).ExecuteDeleteAsync();
        await db.MembershipPlans.Where(plan => plan.Id == data.PlanId).ExecuteDeleteAsync();
    }

    private sealed record TestData(long MemberId, long PlanId, long MembershipId);

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today { get; } = DateOnly.FromDateTime(utcNow.UtcDateTime);
    }
}
