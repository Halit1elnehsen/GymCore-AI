using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GymCore.IntegrationTests;

[CollectionDefinition(PostgresCollection.Name, DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly DbContextOptions<GymCoreDbContext> _options;

    public PostgresFixture()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__GymCoreTest");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings__GymCoreTest is required for PostgreSQL integration tests.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.Database, "gymcore_test", StringComparison.Ordinal))
            throw new InvalidOperationException("Integration tests are allowed only against the gymcore_test database.");

        ConnectionString = builder.ConnectionString;
        _options = new DbContextOptionsBuilder<GymCoreDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
    }

    public string ConnectionString { get; }

    public GymCoreDbContext CreateContext() => new(_options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
