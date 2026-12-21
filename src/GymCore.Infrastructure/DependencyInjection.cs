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

        services.AddDbContext<GymCoreDbContext>(options => options.UseNpgsql(connection.ConnectionString));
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
