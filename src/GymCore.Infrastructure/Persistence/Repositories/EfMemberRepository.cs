using GymCore.Application.Abstractions;
using GymCore.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfMemberRepository(GymCoreDbContext dbContext) : IMemberRepository
{
    public Task<Member?> GetAsync(long id, CancellationToken ct) =>
        dbContext.Members.SingleOrDefaultAsync(member => member.Id == id, ct);

    public async Task<IReadOnlyList<Member>> ListAsync(string? search, CancellationToken ct)
    {
        var query = dbContext.Members.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var escaped = EscapeLikePattern(search.Trim());
            query = query.Where(member => EF.Functions.ILike(member.FullName, $"%{escaped}%", "\\"));
        }

        return await query.OrderBy(member => member.FullName).ThenBy(member => member.Id).ToListAsync(ct);
    }

    public Task<bool> HasHistoryAsync(long memberId, CancellationToken ct) =>
        dbContext.Memberships.AnyAsync(membership => membership.MemberId == memberId, ct);

    public void Add(Member member) => dbContext.Members.Add(member);

    public void Remove(Member member) => dbContext.Members.Remove(member);

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
