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

using GymCore.Application.Analytics;
partial class Smoke
{
    private sealed class DemoClock : IClock
    {
        public static readonly DateOnly Date = new(2026, 12, 22);
        public DateOnly Today => Date;
        public DateTimeOffset UtcNow => new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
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
            var services = new ServiceCollection().AddScoped<BusinessAnalysisService>();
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
