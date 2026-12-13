using System.Text.Json;
using GymCore.Application.Abstractions;
using GymCore.Application.Demo;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using GymCore.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class DemoSeedTests(PostgresFixture fixture)
{
    [Fact]
    public async Task SeedCreatesScenarioOnceAndRefusesRerunWithoutChangingAnyRows()
    {
        var schema = $"demo_seed_{Guid.NewGuid():N}";
        var target = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            SearchPath = schema,
            Pooling = false
        };
        Assert.Equal("gymcore_test", target.Database);
        await using var admin = new NpgsqlConnection(target.ConnectionString);
        await admin.OpenAsync();
        await using var identify = new NpgsqlCommand("SELECT current_database()", admin);
        Assert.Equal("gymcore_test", await identify.ExecuteScalarAsync());
        await using var create = new NpgsqlCommand($"CREATE SCHEMA {schema}", admin);
        await create.ExecuteNonQueryAsync();
        try
        {
            var clock = new MidnightClock();
            await using var provider = new ServiceCollection()
                .AddSingleton<IClock>(clock)
                .AddScoped<IDemoSeedQuery>(sp => new IsolatedSeedQuery(sp.GetRequiredService<GymCoreDbContext>(), schema))
                .AddGymCoreInfrastructure(target.ConnectionString)
                .AddScoped<DemoSeeder>()
                .BuildServiceProvider(validateScopes: true);

            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<GymCoreDbContext>();
                await VerifyTargetAsync(db, schema, CancellationToken.None);
                await db.Database.MigrateAsync();
            }

            async Task<DemoSeedResult> SeedAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<DemoSeeder>()
                    .SeedAsync("gymcore", true, CancellationToken.None);
            }

            Assert.Equal(new DemoSeedResult(3, 3, 3, 2, 1), await SeedAsync());
            var original = await ReadScenarioAsync(provider, clock.Today);
            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(SeedAsync);
            Assert.Contains("Veritabanı boş değil", refusal.Message);
            Assert.Equal(original, await ReadScenarioAsync(provider, clock.Today));
        }
        finally
        {
            // Yalnızca bu denemede başarıyla oluşturulmuş benzersiz şemayı temizle.
            await using var cleanup = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", admin);
            await cleanup.ExecuteNonQueryAsync();
        }
    }

    private static async Task<string> ReadScenarioAsync(IServiceProvider provider, DateOnly today)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
        var rows = new
        {
            Members = await db.Members.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync(),
            Plans = await db.MembershipPlans.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync(),
            Memberships = await db.Memberships.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync(),
            Payments = await db.Payments.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync(),
            Visits = await db.CheckIns.AsNoTracking().OrderBy(row => row.Id).ToArrayAsync()
        };
        Assert.Equal(3, rows.Members.Length);
        Assert.Equal(3, rows.Plans.Length);
        Assert.Equal(3, rows.Memberships.Length);
        Assert.Equal(2, rows.Payments.Length);
        Assert.NotNull(Assert.Single(rows.Visits).CheckOutAt);
        Assert.All(rows.Memberships, membership => Assert.True(membership.StartDate >= today));
        var query = scope.ServiceProvider.GetRequiredService<IStatisticsQuery>();
        var dashboard = await query.GetDashboardAsync(today, CancellationToken.None);
        Assert.Equal(2, dashboard.ActiveMemberCount);
        Assert.Equal(1, dashboard.ExpiringCount);
        Assert.Equal(today.AddDays(6), Assert.Single(dashboard.ExpiringMemberships).LastValidDay);
        Assert.Equal(2300m, dashboard.MonthlyCollections);
        Assert.Equal(1, dashboard.TodayVisits);
        Assert.Contains(dashboard.RecentMemberships, row => row.Status == "Active" && row.Balance == 400m);
        Assert.Contains(dashboard.RecentMemberships, row => row.Status == "Upcoming" && row.StartDate == today.AddDays(3));
        return JsonSerializer.Serialize(rows);
    }

    private static async Task VerifyTargetAsync(GymCoreDbContext db, string schema, CancellationToken ct)
    {
        var target = await db.Database
            .SqlQueryRaw<string>("SELECT current_database() || '.' || current_schema() AS \"Value\"")
            .SingleAsync(ct);
        Assert.Equal($"gymcore_test.{schema}", target);
    }

    private sealed class IsolatedSeedQuery(GymCoreDbContext db, string schema) : IDemoSeedQuery
    {
        public async Task<DemoSeedState> GetStateAsync(CancellationToken ct)
        {
            await VerifyTargetAsync(db, schema, ct);
            var state = await new EfDemoSeedQuery(db).GetStateAsync(ct);
            Assert.Equal("gymcore_test", state.DatabaseName);
            // Gerçek sayımlar korunur. Ad eşlemesi yalnızca bu testin şemasında geçerlidir.
            return state with { DatabaseName = "gymcore" };
        }
    }

    private sealed class MidnightClock : IClock
    {
        // İstanbul'da 13 Aralık 00.05. Önceki güne taşan bir ziyaret tespit edilir.
        public DateTimeOffset UtcNow => new(2026, 12, 12, 21, 5, 0, TimeSpan.Zero);
        public DateOnly Today => new(2026, 12, 13);
    }
}
