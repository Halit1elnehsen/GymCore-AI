using GymCore.Application.Abstractions;
using GymCore.Application.Attendance;
using GymCore.Application.Dashboard;
using GymCore.Application.Demo;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Application.Reports;
using GymCore.Domain.Common;
using GymCore.Domain.Payments;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using GymCore.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace GymCore.IntegrationTests;

[CollectionDefinition("Presentation demo", DisableParallelization = true)]
public sealed class PresentationDemoCollection;

[Collection("Presentation demo")]
public sealed class PresentationDemoIntegrationTests
{
    [Fact]
    public async Task SeedCreatesExactScenarioAndRerunPreservesOperatorEdits()
    {
        await using var sandbox = await DemoSandbox.CreateAsync();
        var result = await sandbox.SeedAsync();
        Assert.True(result.Created);
        Assert.Equal(new DemoSeedState("gymcore_demo", 15, 3, 15, 15, 13), result.State);
        await using (var scope = sandbox.Provider.CreateAsyncScope())
        {
            var members = scope.ServiceProvider.GetRequiredService<MemberService>();
            var selected = (await members.ListAsync(null, default))[0];
            await members.UpdateAsync(selected.Id, new MemberInput("Demo Düzenlenen Kişi", null, null), default);
        }
        var original = await sandbox.FingerprintAsync();
        Assert.False((await sandbox.SeedAsync()).Created);
        Assert.Equal(original, await sandbox.FingerprintAsync());
        await using var statsScope = sandbox.Provider.CreateAsyncScope();
        var dashboard = await statsScope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(default);
        Assert.Equal(11, dashboard.ActiveMemberCount);
        Assert.Equal(3, dashboard.ExpiringCount);
        Assert.Equal(18900m, dashboard.MonthlyCollections);
        Assert.Equal(2, dashboard.TodayVisits);
        Assert.Equal(11, dashboard.WeeklyVisits.Sum(v => v.Count));
        Assert.Equal(7, dashboard.WeeklyVisits.Count);
        Assert.Equal(6, dashboard.MonthlySeries.Count);
        Assert.Equal(dashboard.MonthlyCollections, dashboard.MonthlySeries[^1].Amount);
        Assert.Equal(15, dashboard.MembershipStatuses.Sum(x => x.Count));
        Assert.Equal(3, dashboard.ExpiringMemberships.Count);
        Assert.Equal(10, dashboard.RecentMemberships.Count);
        var peak = dashboard.PeakVisitWindow;
        Assert.Equal(24, peak.HourlyCounts.Count);
        Assert.Equal(peak.TotalVisits, peak.HourlyCounts.Sum());
        Assert.Equal(peak.VisitCount, peak.HourlyCounts[peak.StartHour] + peak.HourlyCounts[(peak.StartHour + 1) % 24]);
    }

    [Fact]
    public async Task ConcurrentInitializersCreateOnlyOneScenario()
    {
        await using var sandbox = await DemoSandbox.CreateAsync();
        var results = await Task.WhenAll(sandbox.SeedAsync(), sandbox.SeedAsync());
        Assert.Single(results, result => result.Created);
        Assert.All(results, result => Assert.Equal(new DemoSeedState("gymcore_demo", 15, 3, 15, 15, 13), result.State));
    }

    [Fact]
    public async Task UnmarkedNonemptySchemaIsRefusedWithoutChangingRows()
    {
        await using var sandbox = await DemoSandbox.CreateAsync();
        await using (var scope = sandbox.Provider.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<MemberService>().CreateAsync(new("Sentetik Korunacak Kişi", null, null), default);
        var original = await sandbox.FingerprintAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => sandbox.SeedAsync());
        Assert.Equal(original, await sandbox.FingerprintAsync());
    }

    [Fact]
    public async Task FailureBeforeSeedMarkerRollsBackEntireScenario()
    {
        await using var sandbox = await DemoSandbox.CreateAsync(failMarker: true);
        var original = await sandbox.FingerprintAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => sandbox.SeedAsync());
        Assert.Equal(original, await sandbox.FingerprintAsync());
    }

    [Fact]
    public async Task ServiceWalkthroughUsesSelectedIdsAndPreservesFinancialHistory()
    {
        await using var sandbox = await DemoSandbox.CreateAsync();
        await sandbox.SeedAsync();
        await using var scope = sandbox.Provider.CreateAsyncScope();
        var members = scope.ServiceProvider.GetRequiredService<MemberService>();
        var plans = scope.ServiceProvider.GetRequiredService<PlanService>();
        var sales = scope.ServiceProvider.GetRequiredService<MembershipService>();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentService>();
        var visits = scope.ServiceProvider.GetRequiredService<AttendanceService>();
        var dashboard = scope.ServiceProvider.GetRequiredService<DashboardService>();
        var before = await dashboard.GetAsync(default);
        var selected = await members.CreateAsync(new("Sentetik Aynı İsim", null, null), default);
        var other = await members.CreateAsync(new("Sentetik Aynı İsim", null, null), default);
        var plan = await plans.CreateAsync(new("Sunum Akış Paketi", 30, 1000m), default);
        var sale = await sales.SellAsync(selected.Id, plan.Id, DemoClock.Date, default);
        Assert.NotEqual(selected.Id, other.Id);
        Assert.Single(await sales.ListAsync(selected.Id, default));
        Assert.Empty(await sales.ListAsync(other.Id, default));
        await payments.RecordPaymentAsync(sale.Id, 400m, PaymentMethod.Cash, default);
        Assert.Equal(600m, await payments.GetBalanceAsync(sale.Id, default));
        await visits.CheckInAsync(selected.Id, default);
        await visits.CheckOutAsync(selected.Id, default);
        var after = await dashboard.GetAsync(default);
        Assert.Equal(before.ActiveMemberCount + 1, after.ActiveMemberCount);
        Assert.Equal(before.MonthlyCollections + 400m, after.MonthlyCollections);
        Assert.Equal(before.TodayVisits + 1, after.TodayVisits);
        await plans.UpdateAsync(plan.Id, new("Düzenlenen Akış Paketi", 60, 1500m), default);
        var historical = Assert.Single(await sales.ListAsync(selected.Id, default));
        Assert.Equal("Sunum Akış Paketi", historical.PlanName);
        Assert.Equal(1000m, historical.AgreedPrice);
        await Assert.ThrowsAsync<DomainException>(() => members.DeleteAsync(selected.Id, default));
        await Assert.ThrowsAsync<DomainException>(() => plans.DeleteAsync(plan.Id, default));
        Assert.Single(await payments.ListAsync(sale.Id, default));
        Assert.Single(await visits.ListAsync(selected.Id, default));
        var bytes = await scope.ServiceProvider.GetRequiredService<GymReportService>()
            .GenerateSummaryPdfAsync(DemoClock.Date.AddDays(-29), DemoClock.Date, default);
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }

    [Fact]
    public async Task FreezeBlocksAdmissionAndEarlyReleasePreservesPaymentHistory()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();
        await sandbox.SeedAsync();
        long id,person;DateOnly original;
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            var item=(await service.ListAsync(null,default)).Single(x=>x.MemberName=="Demo Üye 01");
            id=item.Id;person=item.MemberId;original=item.EndDateExclusive;
            await service.FreezeAsync(id,DemoClock.Date,DemoClock.Date.AddDays(6),"Sağlık",default);
        }
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var services=scope.ServiceProvider;
            var item=await services.GetRequiredService<MembershipService>().GetAsync(id,default);
            Assert.Equal("Frozen",item!.Status);
            Assert.Equal(original.AddDays(6),item.EndDateExclusive);
            var error=await Assert.ThrowsAsync<DomainException>(()=>services.GetRequiredService<AttendanceService>().CheckInAsync(person,default));
            Assert.Equal("attendance.membership_frozen",error.MessageKey);
            var dashboard=await services.GetRequiredService<DashboardService>().GetAsync(default);
            Assert.Equal(10,dashboard.ActiveMemberCount);
            Assert.Equal(1,dashboard.MembershipStatuses.Single(s=>s.Status=="Frozen").Count);
        }
        ((DemoClock)sandbox.Provider.GetRequiredService<IClock>()).Current=DemoClock.Date.AddDays(2);
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var services=scope.ServiceProvider;
            var service=services.GetRequiredService<MembershipService>();
            await service.ReleaseFreezeAsync(id,default);
            var item=await service.GetAsync(id,default);
            Assert.Equal(original.AddDays(2),item!.EndDateExclusive);
            var history=await service.GetFreezeHistoryAsync(id,default);
            Assert.Equal(2,history.Single().ExtensionDays);
            Assert.Equal(2,(await services.GetRequiredService<PaymentService>().ListAsync(id,default)).Count);
            await services.GetRequiredService<AttendanceService>().CheckInAsync(person,default);
        }
    }

    [Fact]
    public async Task FreezeRejectsOverlapAndOpenVisitsWithoutChangingRows()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();await sandbox.SeedAsync();
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            var all=await service.ListAsync(null,default);
            var item=all.Single(x=>x.MemberName=="Demo Üye 01");
            await service.SellAsync(item.MemberId,item.PlanId,item.EndDateExclusive,default);
        }
        var baseline=await sandbox.FingerprintAsync();
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            var item=(await service.ListAsync(null,default)).First(x=>x.MemberName=="Demo Üye 01" && x.Status=="Active");
            var error=await Assert.ThrowsAsync<DomainException>(()=>service.FreezeAsync(item.Id,DemoClock.Date,DemoClock.Date.AddDays(2),"Ara",default));
            Assert.Equal("membership.overlap",error.MessageKey);
        }
        Assert.Equal(baseline,await sandbox.FingerprintAsync());
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            var item=(await service.ListAsync(null,default)).Single(x=>x.MemberName=="Demo Üye 04");
            var error=await Assert.ThrowsAsync<DomainException>(()=>service.FreezeAsync(item.Id,DemoClock.Date,DemoClock.Date.AddDays(2),"Ara",default));
            Assert.Equal("freeze.open_visit",error.MessageKey);
        }
        Assert.Equal(baseline,await sandbox.FingerprintAsync());
    }

    [Fact]
    public async Task AdditiveFreezeMigrationPreservesExistingRows()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();await sandbox.SeedAsync();
        var baseline=await sandbox.FingerprintAsync();
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var db=scope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
            var migrator=Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(db);
            await migrator.MigrateAsync("20261211201835_AddPaymentMethodConstraint");
            await db.Database.MigrateAsync();
            Assert.Equal(0,await db.MembershipFreezes.CountAsync());
        }
        Assert.Equal(baseline,await sandbox.FingerprintAsync());
    }

    [Fact]
    public async Task ConcurrentFreezeAndSaleCannotCreateOverlappingMemberships()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();await sandbox.SeedAsync();
        long id,person,plan;DateOnly end;
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var item=(await scope.ServiceProvider.GetRequiredService<MembershipService>().ListAsync(null,default)).Single(x=>x.MemberName=="Demo Üye 01");
            id=item.Id;person=item.MemberId;plan=item.PlanId;end=item.EndDateExclusive;
        }
        async Task<bool> Freeze(){await using var scope=sandbox.Provider.CreateAsyncScope();try{await scope.ServiceProvider.GetRequiredService<MembershipService>().FreezeAsync(id,DemoClock.Date,DemoClock.Date.AddDays(3),"Ara",default);return true;}catch(DomainException e)when(e.MessageKey=="membership.overlap"){return false;}}
        async Task<bool> Sell(){await using var scope=sandbox.Provider.CreateAsyncScope();try{await scope.ServiceProvider.GetRequiredService<MembershipService>().SellAsync(person,plan,end,default);return true;}catch(DomainException e)when(e.MessageKey=="membership.overlap"){return false;}}
        Assert.Single(await Task.WhenAll(Freeze(),Sell()), success=>success);
    }

    [Fact]
    public async Task ScheduledFreezeExpiresAndBothHistoryAndExtensionPersist()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();await sandbox.SeedAsync();
        long id;DateOnly end;
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            var item=(await service.ListAsync(null,default)).Single(x=>x.MemberName=="Demo Üye 06");
            id=item.Id;end=item.EndDateExclusive;
            await service.FreezeAsync(id,DemoClock.Date.AddDays(1),DemoClock.Date.AddDays(3),"Seyahat",default);
            Assert.True((await service.GetAsync(id,default))!.HasPendingFreeze);
            Assert.Equal("Active",(await service.GetAsync(id,default))!.Status);
        }
        var clock=(DemoClock)sandbox.Provider.GetRequiredService<IClock>();
        clock.Current=DemoClock.Date.AddDays(1);
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            Assert.Equal("Frozen",(await service.GetAsync(id,default))!.Status);
            var metrics=await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(default);
            Assert.Equal("Frozen",metrics.RecentMemberships.Single(x=>x.Id==id).Status);
        }
        clock.Current=DemoClock.Date.AddDays(3);
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var service=scope.ServiceProvider.GetRequiredService<MembershipService>();
            Assert.Equal("Active",(await service.GetAsync(id,default))!.Status);
            Assert.Equal(end.AddDays(2),(await service.GetAsync(id,default))!.EndDateExclusive);
            Assert.False((await service.GetAsync(id,default))!.HasPendingFreeze);
            Assert.Equal(2,(await service.GetFreezeHistoryAsync(id,default)).Single().ExtensionDays);
            await Assert.ThrowsAsync<DomainException>(()=>service.ReleaseFreezeAsync(id,default));
        }
    }

    [Fact]
    public async Task MemberFiltersReactivationAndDeletionPreserveRelatedHistory()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();await sandbox.SeedAsync();
        var before=await sandbox.FingerprintAsync();
        await using(var scope=sandbox.Provider.CreateAsyncScope()){
            var sp=scope.ServiceProvider;
            var service=sp.GetRequiredService<MemberService>();
            var people=await service.ListAsync(null,default);
            var selected=people.Single(x=>x.FullName=="Demo Üye 01");
            Assert.True(await service.HasHistoryAsync(selected.Id,default));
            await service.DeactivateAsync(selected.Id,default);
            Assert.Equal(14,(await service.ListAsync(null,default,MemberStatusFilter.Active)).Count);
            Assert.Single(await service.ListAsync("Üye 01",default,MemberStatusFilter.Inactive));
            Assert.Empty(await service.ListAsync("Üye 01",default,MemberStatusFilter.Active));
            var repeat=await Assert.ThrowsAsync<DomainException>(()=>service.DeactivateAsync(selected.Id,default));
            Assert.Equal("member.already_inactive",repeat.MessageKey);
            var deletion=await Assert.ThrowsAsync<DomainException>(()=>service.DeleteAsync(selected.Id,default));
            Assert.Equal("member.has_history",deletion.MessageKey);
            await service.ActivateAsync(selected.Id,default);
            Assert.Equal(15,(await service.ListAsync(null,default,MemberStatusFilter.Active)).Count);
            Assert.Empty(await service.ListAsync(null,default,MemberStatusFilter.Inactive));
            var repeated=await Assert.ThrowsAsync<DomainException>(()=>service.ActivateAsync(selected.Id,default));
            Assert.Equal("member.already_active",repeated.MessageKey);
            Assert.Equal(11,(await sp.GetRequiredService<DashboardService>().GetAsync(default)).ActiveMemberCount);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(()=>service.ListAsync(null,default,(MemberStatusFilter)99));
        }
        Assert.Equal(before,await sandbox.FingerprintAsync());
    }

    [Fact]
    public async Task OnlyHistoryFreeMemberCanBePermanentlyDeleted()
    {
        await using var sandbox=await DemoSandbox.CreateAsync();await sandbox.SeedAsync();
        await using var scope=sandbox.Provider.CreateAsyncScope();
        var service=scope.ServiceProvider.GetRequiredService<MemberService>();
        var fresh=await service.CreateAsync(new MemberInput("Sentetik Silinebilir",null,null),default);
        Assert.False(await service.HasHistoryAsync(fresh.Id,default));
        await service.DeactivateAsync(fresh.Id,default);
        await service.DeleteAsync(fresh.Id,default);
        Assert.DoesNotContain(await service.ListAsync(null,default),m=>m.Id==fresh.Id);
        var future=(await scope.ServiceProvider.GetRequiredService<MembershipService>().ListAsync(null,default)).Single(x=>x.Status=="Upcoming");
        await scope.ServiceProvider.GetRequiredService<MembershipService>().CancelAsync(future.Id,default);
        var error=await Assert.ThrowsAsync<DomainException>(()=>service.DeleteAsync(future.MemberId,default));
        Assert.Equal("member.has_history",error.MessageKey);
    }

    private sealed class DemoClock : IClock
    {
        public static readonly DateOnly Date = new(2026, 12, 22);
        public DateOnly Current { get; set; } = Date;
        public DateOnly Today => Current;
        public DateTimeOffset UtcNow => new(Current.ToDateTime(new TimeOnly(12,0)), TimeSpan.Zero);
    }

    private sealed class FailingMarker(GymCoreDbContext db) : IPresentationDemoState
    {
        public Task<PresentationDemoState> AcquireAsync(CancellationToken ct) => new EfPresentationDemoState(db).AcquireAsync(ct);
        public Task MarkInitializedAsync(CancellationToken ct) => throw new InvalidOperationException("Synthetic marker failure.");
    }

    private sealed class DemoSandbox(string baseConnection, string schema, ServiceProvider provider) : IAsyncDisposable
    {
        public ServiceProvider Provider { get; } = provider;

        public static async Task<DemoSandbox> CreateAsync(bool failMarker = false)
        {
            var setting = Environment.GetEnvironmentVariable("ConnectionStrings__GymCoreDemo")
                ?? (OperatingSystem.IsWindows() ? Environment.GetEnvironmentVariable("ConnectionStrings__GymCoreDemo", EnvironmentVariableTarget.User) : null);
            if (string.IsNullOrWhiteSpace(setting)) throw new InvalidOperationException("ConnectionStrings__GymCoreDemo is required; tests cannot redirect to production/test.");
            var target = new NpgsqlConnectionStringBuilder(setting) { Pooling = false };
            if (target.Database != "gymcore_demo" || !string.IsNullOrWhiteSpace(target.SearchPath))
                throw new InvalidOperationException("Presentation tests require gymcore_demo with no supplied schema override.");
            var schema = $"presentation_demo_{Guid.NewGuid():N}";
            await using var admin = new NpgsqlConnection(target.ConnectionString);
            await admin.OpenAsync();
            await using var identify = new NpgsqlCommand("SELECT current_database()", admin);
            if ((string)(await identify.ExecuteScalarAsync())! != "gymcore_demo") throw new InvalidOperationException("Actual demo target mismatch.");
            await using (var create = new NpgsqlCommand($"CREATE SCHEMA {schema}", admin)) await create.ExecuteNonQueryAsync();
            var original = target.ConnectionString;
            target.SearchPath = schema;
            var services = new ServiceCollection().AddSingleton<IClock, DemoClock>();
            if (failMarker) services.AddScoped<IPresentationDemoState, FailingMarker>();
            var provider = services.AddGymCoreDemoInfrastructure(target.ConnectionString)
                .AddScoped<PresentationDemoSeeder>().AddScoped<MemberService>().AddScoped<PlanService>()
                .AddScoped<MembershipService>().AddScoped<PaymentService>().AddScoped<AttendanceService>()
                .AddScoped<DashboardService>().BuildServiceProvider(validateScopes: true);
            var sandbox = new DemoSandbox(original, schema, provider);
            try
            {
                await using var scope = provider.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<GymCoreDbContext>().Database.MigrateAsync();
                return sandbox;
            }
            catch { await sandbox.DisposeAsync(); throw; }
        }

        public async Task<PresentationDemoSeedResult> SeedAsync()
        {
            await using var scope = Provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<PresentationDemoSeeder>().SeedAsync("gymcore_demo", true, default);
        }

        public async Task<string> FingerprintAsync()
        {
            await using var scope = Provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
            var result = new List<string>();
            await db.Database.OpenConnectionAsync();
            foreach (var table in new[] { "members", "membership_plans", "memberships", "payments", "check_ins" })
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                // Identifiers are exclusively the fixed business-table allowlist above.
                command.CommandText = $"SELECT md5(COALESCE(string_agg(row_to_json(t)::text, E'\\n' ORDER BY id),'')) FROM {table} t";
                result.Add((string)(await command.ExecuteScalarAsync())!);
            }
            result.Add(await db.Database.SqlQueryRaw<string>("SELECT COALESCE(obj_description(oid, 'pg_namespace'),'') AS \"Value\" FROM pg_namespace WHERE nspname=current_schema()").SingleAsync());
            return string.Join("|", result);
        }

        public async ValueTask DisposeAsync()
        {
            await Provider.DisposeAsync();
            await using var connection = new NpgsqlConnection(baseConnection);
            await connection.OpenAsync();
            await using var identify = new NpgsqlCommand("SELECT current_database()", connection);
            if ((string)(await identify.ExecuteScalarAsync())! != "gymcore_demo" ||
                !System.Text.RegularExpressions.Regex.IsMatch(schema, "^presentation_demo_[0-9a-f]{32}$"))
                throw new InvalidOperationException("Owned demo-schema cleanup guard failed.");
            await using var drop = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
