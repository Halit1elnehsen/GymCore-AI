using GymCore.Application.Abstractions;
using GymCore.Application.Attendance;
using GymCore.Domain.Attendance;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfAttendanceRepository(GymCoreDbContext dbContext) : IAttendanceRepository
{
    public Task<CheckIn?> FindOpenByMemberAsync(long memberId, CancellationToken ct)
    {
        var query = from checkIn in dbContext.CheckIns
                    join membership in dbContext.Memberships on checkIn.MembershipId equals membership.Id
                    where membership.MemberId == memberId && checkIn.CheckOutAt == null
                    select checkIn;
        return query.SingleOrDefaultAsync(ct);
    }

    public Task<bool> HasVisitsAsync(long membershipId, CancellationToken ct) =>
        dbContext.CheckIns.AnyAsync(checkIn => checkIn.MembershipId == membershipId, ct);

    public async Task<IReadOnlyList<VisitDto>> ListDtosAsync(long? memberId, CancellationToken ct)
    {
        var query = from checkIn in dbContext.CheckIns.AsNoTracking()
                    join membership in dbContext.Memberships.AsNoTracking() on checkIn.MembershipId equals membership.Id
                    join member in dbContext.Members.AsNoTracking() on membership.MemberId equals member.Id
                    where !memberId.HasValue || membership.MemberId == memberId.Value
                    orderby checkIn.CheckInAt descending, checkIn.Id descending
                    select new VisitDto(checkIn.Id, checkIn.MembershipId, membership.MemberId, member.FullName,
                        checkIn.CheckInAt, checkIn.CheckOutAt);
        return await query.ToListAsync(ct);
    }

    public async Task<VisitDto?> GetDtoAsync(long visitId, CancellationToken ct)
    {
        var query = from checkIn in dbContext.CheckIns.AsNoTracking()
                    join membership in dbContext.Memberships.AsNoTracking() on checkIn.MembershipId equals membership.Id
                    join member in dbContext.Members.AsNoTracking() on membership.MemberId equals member.Id
                    where checkIn.Id == visitId
                    select new VisitDto(checkIn.Id, checkIn.MembershipId, membership.MemberId, member.FullName,
                        checkIn.CheckInAt, checkIn.CheckOutAt);
        return await query.SingleOrDefaultAsync(ct);
    }

    public void Add(CheckIn checkIn) => dbContext.CheckIns.Add(checkIn);
}
