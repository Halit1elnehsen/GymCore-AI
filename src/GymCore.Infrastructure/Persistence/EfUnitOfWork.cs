using GymCore.Application.Abstractions;
using GymCore.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace GymCore.Infrastructure.Persistence;

public sealed class EfUnitOfWork(GymCoreDbContext dbContext) : IUnitOfWork
{
    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(operation);
        if (dbContext.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Nested unit-of-work transactions are not supported.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await dbContext.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "ux_membership_plans_name_lower"
            })
        {
            await RollbackPreservingOriginalAsync(transaction);
            throw new DomainException("plan.name.duplicate");
        }
        catch
        {
            await RollbackPreservingOriginalAsync(transaction);
            throw;
        }
    }

    public Task<int> SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);

    public Task LockMemberAsync(long memberId, CancellationToken ct) => LockRowAsync("members", memberId, "member.not_found", ct);

    public Task LockPlanAsync(long planId, CancellationToken ct) => LockRowAsync("membership_plans", planId, "plan.not_found", ct);

    private async Task LockRowAsync(string table, long id, string missingKey, CancellationToken ct)
    {
        var transaction = dbContext.Database.CurrentTransaction
            ?? throw new InvalidOperationException("Row locks require an active unit-of-work transaction.");
        var connection = dbContext.Database.GetDbConnection();

        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = $"SELECT id FROM {table} WHERE id = @id FOR UPDATE";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "id";
        parameter.Value = id;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(ct);
        if (result is null or DBNull)
            throw new DomainException(missingKey);
    }

    private static async Task RollbackPreservingOriginalAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch
        {
            // Preserve the original operation or cancellation failure.
        }
    }
}
