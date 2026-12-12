using GymCore.Domain.Members;

namespace GymCore.Application.Abstractions;

public interface IMemberRepository
{
    Task<Member?> GetAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<Member>> ListAsync(string? search, CancellationToken ct);
    Task<bool> HasHistoryAsync(long memberId, CancellationToken ct);
    void Add(Member member);
    void Remove(Member member);
}
