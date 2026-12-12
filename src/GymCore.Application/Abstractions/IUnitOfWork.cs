namespace GymCore.Application.Abstractions;

public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct);
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task LockMemberAsync(long memberId, CancellationToken ct);
    Task LockPlanAsync(long planId, CancellationToken ct);
}
