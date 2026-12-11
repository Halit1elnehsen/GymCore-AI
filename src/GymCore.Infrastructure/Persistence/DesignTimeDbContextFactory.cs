using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace GymCore.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GymCoreDbContext>
{
    public GymCoreDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__GymCore");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings__GymCore must be set for design-time database operations.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.Database, "gymcore", StringComparison.Ordinal))
            throw new InvalidOperationException("Design-time database operations are restricted to gymcore.");

        var options = new DbContextOptionsBuilder<GymCoreDbContext>()
            .UseNpgsql(builder.ConnectionString)
            .Options;
        return new GymCoreDbContext(options);
    }
}
