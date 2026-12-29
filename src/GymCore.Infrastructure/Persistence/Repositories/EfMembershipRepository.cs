using GymCore.Application.Abstractions;
using GymCore.Application.Memberships;
using GymCore.Domain.Memberships;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfMembershipRepository(GymCoreDbContext dbContext, IClock clock) : IMembershipRepository
{
    public Task<Membership?> GetAsync(long id, CancellationToken ct) =>
        dbContext.Memberships.Include(m => m.Freezes).SingleOrDefaultAsync(membership => membership.Id == id, ct);

    public async Task<IReadOnlyList<Membership>> ListByMemberAsync(long memberId, CancellationToken ct) =>
        await dbContext.Memberships.AsNoTracking().Include(m => m.Freezes)
            .Where(membership => membership.MemberId == memberId)
            .OrderBy(membership => membership.StartDate)
            .ThenBy(membership => membership.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<MembershipDto>> ListDtosAsync(long? memberId, CancellationToken ct)
    {
        var today = clock.Today;
        var query = from membership in dbContext.Memberships.AsNoTracking()
                    join member in dbContext.Members.AsNoTracking() on membership.MemberId equals member.Id
                    let paid = dbContext.Payments.Where(payment => payment.MembershipId == membership.Id)
                        .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m
                    where !memberId.HasValue || membership.MemberId == memberId.Value
                    orderby membership.StartDate descending, membership.Id descending
                    select new MembershipDto(
                        membership.Id,
                        membership.MemberId,
                        membership.PlanId,
                        member.FullName,
                        membership.PlanNameSnapshot,
                        membership.StartDate,
                        membership.EndDateExclusive,
                        membership.AgreedPrice,
                        membership.AgreedPrice - paid,
                        membership.CancelledAt != null ? "Cancelled"
                            : membership.StartDate > today ? "Upcoming"
                            : membership.Freezes.Any(f => f.StartDate <= today && today < f.EndDateExclusive && (f.ReleasedOn == null || today < f.ReleasedOn)) ? "Frozen"
                            : today < membership.EndDateExclusive ? "Active"
                            : "Expired") {
                                HasPendingFreeze = membership.Freezes.Any(f => f.ReleasedOn == null && today < f.EndDateExclusive)
                            };

        return await query.ToListAsync(ct);
    }

    public async Task<MembershipDto?> GetDtoAsync(long id, CancellationToken ct)
    {
        var today = clock.Today;
        var query = from membership in dbContext.Memberships.AsNoTracking()
                    join member in dbContext.Members.AsNoTracking() on membership.MemberId equals member.Id
                    let paid = dbContext.Payments.Where(payment => payment.MembershipId == membership.Id)
                        .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m
                    where membership.Id == id
                    select new MembershipDto(
                        membership.Id,
                        membership.MemberId,
                        membership.PlanId,
                        member.FullName,
                        membership.PlanNameSnapshot,
                        membership.StartDate,
                        membership.EndDateExclusive,
                        membership.AgreedPrice,
                        membership.AgreedPrice - paid,
                        membership.CancelledAt != null ? "Cancelled"
                            : membership.StartDate > today ? "Upcoming"
                            : membership.Freezes.Any(f => f.StartDate <= today && today < f.EndDateExclusive && (f.ReleasedOn == null || today < f.ReleasedOn)) ? "Frozen"
                            : today < membership.EndDateExclusive ? "Active"
                            : "Expired") {
                                HasPendingFreeze = membership.Freezes.Any(f => f.ReleasedOn == null && today < f.EndDateExclusive)
                            };
        return await query.SingleOrDefaultAsync(ct);
    }

    public Task<long?> GetMemberIdAsync(long membershipId, CancellationToken ct) =>
        dbContext.Memberships.AsNoTracking()
            .Where(membership => membership.Id == membershipId)
            .Select(membership => (long?)membership.MemberId)
            .SingleOrDefaultAsync(ct);

    public void Add(Membership membership) => dbContext.Memberships.Add(membership);
}
