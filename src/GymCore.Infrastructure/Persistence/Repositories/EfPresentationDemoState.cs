using GymCore.Application.Abstractions;
using GymCore.Application.Demo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfPresentationDemoState(GymCoreDbContext db) : IPresentationDemoState
{
    public async Task<PresentationDemoState> AcquireAsync(CancellationToken ct)
    {
        await VerifyTargetAsync(ct);
        var counts = await new EfDemoSeedQuery(db).GetStateAsync(ct);
        var comment = await db.Database.SqlQueryRaw<string>(
            "SELECT COALESCE(obj_description(oid, 'pg_namespace'), '') AS \"Value\" FROM pg_namespace WHERE nspname = current_schema()")
            .SingleAsync(ct);
        return new(counts, comment.StartsWith("gymcore-ai:", StringComparison.Ordinal) ? comment : null);
    }

    public async Task MarkInitializedAsync(CancellationToken ct)
    {
        var schema = await VerifyTargetAsync(ct);
        using var builder = new NpgsqlCommandBuilder();
        // Schema is obtained from PostgreSQL, quoted as an identifier; version is a fixed application constant.
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = $"COMMENT ON SCHEMA {builder.QuoteIdentifier(schema)} IS '{PresentationDemoPolicy.SeedVersion}'";
        await command.ExecuteNonQueryAsync(ct);
    }

    private async Task<string> VerifyTargetAsync(CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Presentation demo metadata requires an active transaction.");
        var connection = db.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = db.Database.CurrentTransaction.GetDbTransaction();
        command.CommandText = "SELECT current_database(), current_schema()";
        await using var reader = await command.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        if (reader.GetString(0) != PresentationDemoPolicy.DatabaseName)
            throw new InvalidOperationException("Sunum demo yazmaları yalnız gerçek gymcore_demo veritabanında kullanılabilir.");
        var schema = reader.GetString(1);
        if (schema != "public" && !System.Text.RegularExpressions.Regex.IsMatch(schema, "^presentation_demo_[0-9a-f]{32}$"))
            throw new InvalidOperationException("Unexpected presentation demo schema.");
        return schema;
    }
}
