using GymCore.Application.Abstractions;
using GymCore.Infrastructure.Persistence;
using GymCore.Infrastructure.Persistence.Repositories;
using GymCore.Infrastructure.Analytics;
using GymCore.Application.Reports;
using GymCore.Infrastructure.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace GymCore.Infrastructure;

public static class DependencyInjection
{
    public static string ValidateProductionConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("A GymCore database connection string is required.", nameof(connectionString));

        var connection = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(connection.Database, "gymcore", StringComparison.Ordinal))
            throw new InvalidOperationException("GymCore can connect only to the gymcore database.");

        return connection.ConnectionString;
    }

    public static IServiceCollection AddGymCoreInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("A GymCore database connection string is required.", nameof(connectionString));

        var connection = new NpgsqlConnectionStringBuilder(connectionString);
        if (connection.Database is not ("gymcore" or "gymcore_test"))
            throw new ArgumentException("GymCore can connect only to gymcore or gymcore_test.", nameof(connectionString));

        return AddInfrastructure(services, connection.ConnectionString);
    }

    public static async Task<string> ValidatePreparedDemoAsync(string setting, CancellationToken ct)
    {
        var target = new NpgsqlConnectionStringBuilder(setting);
        if (target.Database != GymCore.Application.Demo.PresentationDemoPolicy.DatabaseName ||
            target.Host is not ("localhost" or "127.0.0.1" or "::1") ||
            !string.IsNullOrWhiteSpace(target.SearchPath) || !string.IsNullOrWhiteSpace(target.Options))
            throw new InvalidOperationException("Expected a local presentation database.");

        target.SearchPath = "public";
        await using var connection = new NpgsqlConnection(target.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT current_database() = 'gymcore_demo' AND current_schema() = 'public'
              AND obj_description(oid, 'pg_namespace') = @version
            FROM pg_namespace WHERE nspname = 'public'
            """, connection);
        command.Parameters.AddWithValue("version", GymCore.Application.Demo.PresentationDemoPolicy.SeedVersion);
        if (await command.ExecuteScalarAsync(ct) is not true)
            throw new InvalidOperationException("Presentation database is not prepared.");
        return target.ConnectionString;
    }

    public static IServiceCollection AddGymCoreDemoInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        var connection = new NpgsqlConnectionStringBuilder(connectionString);
        if (connection.Database != GymCore.Application.Demo.PresentationDemoPolicy.DatabaseName)
            throw new ArgumentException("Presentation demo requires exactly gymcore_demo.", nameof(connectionString));
        services.TryAddScoped<IPresentationDemoState, EfPresentationDemoState>();
        return AddInfrastructure(services, connection.ConnectionString);
    }

    private static IServiceCollection AddInfrastructure(IServiceCollection services, string connectionString)
    {
        services.AddDbContext<GymCoreDbContext>(options => options.UseNpgsql(connectionString));
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddScoped<IUnitOfWork, EfUnitOfWork>();
        services.TryAddScoped<IMemberRepository, EfMemberRepository>();
        services.TryAddScoped<IPlanRepository, EfPlanRepository>();
        services.TryAddScoped<IMembershipRepository, EfMembershipRepository>();
        services.TryAddScoped<IPaymentRepository, EfPaymentRepository>();
        services.TryAddScoped<IAttendanceRepository, EfAttendanceRepository>();
        services.TryAddScoped<IStatisticsQuery, EfStatisticsQuery>();
        services.TryAddScoped<IGymReportDocumentGenerator, QuestPdfGymReportDocumentGenerator>();
        services.TryAddScoped<GymReportService>();
        services.TryAddScoped<IDemoSeedQuery, EfDemoSeedQuery>();
        services.AddHttpClient(nameof(GeminiBusinessAnalyst), client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
        services.TryAddScoped<IBusinessAnalyst>(provider => new GeminiBusinessAnalyst(
            provider.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(GeminiBusinessAnalyst))));
        return services;
    }
}
