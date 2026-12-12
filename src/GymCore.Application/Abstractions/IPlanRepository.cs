using GymCore.Domain.Memberships;

namespace GymCore.Application.Abstractions;

public interface IPlanRepository
{
    Task<MembershipPlan?> GetAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<MembershipPlan>> ListAsync(CancellationToken ct);
    Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken ct);
    Task<bool> HasHistoryAsync(long planId, CancellationToken ct);
    void Add(MembershipPlan plan);
    void Remove(MembershipPlan plan);
}
