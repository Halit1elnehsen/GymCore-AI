using GymCore.Application.Memberships;
using GymCore.Domain.Memberships;

namespace GymCore.Application.Abstractions;

public interface IMembershipRepository
{
    Task<Membership?> GetAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<Membership>> ListByMemberAsync(long memberId, CancellationToken ct);
    Task<IReadOnlyList<MembershipDto>> ListDtosAsync(long? memberId, CancellationToken ct);
    Task<MembershipDto?> GetDtoAsync(long id, CancellationToken ct);
    Task<long?> GetMemberIdAsync(long membershipId, CancellationToken ct);
    void Add(Membership membership);
}
