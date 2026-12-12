using GymCore.Application.Abstractions;
using GymCore.Domain.Members;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class ConcurrencyTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FailedTransactionRollsBack()
    {
        await using var firstDb = fixture.CreateContext();
        var before = await firstDb.Members.CountAsync();
        var unitOfWork = new EfUnitOfWork(firstDb);

        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.ExecuteAsync<bool>(async ct =>
        {
            firstDb.Members.Add(Member.Create("Rollback Test", null, null, UtcNow));
            await unitOfWork.SaveChangesAsync(ct);
            throw new InvalidOperationException("synthetic rollback");
        }, CancellationToken.None));

        await using var independentDb = fixture.CreateContext();
        Assert.Equal(before, await independentDb.Members.CountAsync());
    }

    [Fact]
    public async Task MemberLockSerializesWrites()
    {
        var member = Member.Create($"Lock Test {Guid.NewGuid():N}", null, null, UtcNow);
        await using (var seedDb = fixture.CreateContext())
        {
            seedDb.Members.Add(member);
            await seedDb.SaveChangesAsync();
        }

        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var firstUow = new EfUnitOfWork(firstDb);
        var secondUow = new EfUnitOfWork(secondDb);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var firstLocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondLocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = firstUow.ExecuteAsync(async ct =>
        {
            await firstUow.LockMemberAsync(member.Id, ct);
            firstLocked.SetResult();
            await releaseFirst.Task.WaitAsync(ct);
            return true;
        }, timeout.Token);

        try
        {
            await firstLocked.Task.WaitAsync(timeout.Token);
            var second = secondUow.ExecuteAsync(async ct =>
            {
                await secondUow.LockMemberAsync(member.Id, ct);
                secondLocked.SetResult();
                return true;
            }, timeout.Token);

            await Task.Delay(TimeSpan.FromMilliseconds(200), timeout.Token);
            Assert.False(secondLocked.Task.IsCompleted);

            releaseFirst.SetResult();
            Assert.True(await first.WaitAsync(timeout.Token));
            Assert.True(await second.WaitAsync(timeout.Token));
            Assert.True(secondLocked.Task.IsCompletedSuccessfully);
        }
        finally
        {
            releaseFirst.TrySetResult();
        }

        await using var cleanupDb = fixture.CreateContext();
        cleanupDb.Members.Remove(member);
        await cleanupDb.SaveChangesAsync();
    }

    [Fact]
    public void TodayUsesIstanbul()
    {
        var clock = new SystemClock(new FixedTimeProvider(UtcNow: new DateTimeOffset(2026, 12, 10, 21, 1, 0, TimeSpan.Zero)));

        Assert.Equal(new DateOnly(2026, 12, 11), clock.Today);
    }

    [Fact]
    public void InfrastructureServicesUseScopedDatabaseContexts()
    {
        using var provider = new ServiceCollection()
            .AddGymCoreInfrastructure(fixture.ConnectionString)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var firstContext = firstScope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
        var secondContext = secondScope.ServiceProvider.GetRequiredService<GymCoreDbContext>();

        Assert.Same(firstContext, firstScope.ServiceProvider.GetRequiredService<GymCoreDbContext>());
        Assert.NotSame(firstContext, secondContext);
        Assert.IsType<EfUnitOfWork>(firstScope.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    private sealed class FixedTimeProvider(DateTimeOffset UtcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
