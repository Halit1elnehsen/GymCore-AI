using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Dashboard;
using GymCore.Application.Memberships;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence;

public sealed class EfStatisticsQuery(GymCoreDbContext db) : IStatisticsQuery
{
    private static readonly TimeZoneInfo Istanbul = FindIstanbulTimeZone();

    public async Task<DashboardDto> GetDashboardAsync(DateOnly today, CancellationToken ct)
    {
        var tomorrow = today.AddDays(1);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var sixMonthsStart = monthStart.AddMonths(-5);
        var activeCount = await ActiveMembers(today).CountAsync(ct);
        var expiringQuery = ExpiringMemberships(today);
        var expiringCount = await expiringQuery.CountAsync(ct);
        var monthlyCollections = await SumPaymentsAsync(monthStart, nextMonth, ct);
        var todayVisits = await CountVisitsAsync(today, tomorrow, ct);

        var series = new List<MonthlyCollectionDto>(6);
        for (var month = sixMonthsStart; month <= monthStart; month = month.AddMonths(1))
            series.Add(new MonthlyCollectionDto(month, await SumPaymentsAsync(month, month.AddMonths(1), ct)));

        var statuses = new[]
        {
            new StatusCountDto("Cancelled", await db.Memberships.CountAsync(row => row.CancelledAt != null, ct)),
            new StatusCountDto("Upcoming", await db.Memberships.CountAsync(row => row.CancelledAt == null && row.StartDate > today, ct)),
            new StatusCountDto("Active", await db.Memberships.CountAsync(row => row.CancelledAt == null && row.StartDate <= today && today < row.EndDateExclusive, ct)),
            new StatusCountDto("Expired", await db.Memberships.CountAsync(row => row.CancelledAt == null && row.EndDateExclusive <= today, ct))
        };
        var expiring = await (from membership in db.Memberships.AsNoTracking()
                              join member in db.Members.AsNoTracking() on membership.MemberId equals member.Id
                              let paid = db.Payments.Where(payment => payment.MembershipId == membership.Id)
                                  .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m
                              where membership.CancelledAt == null && member.IsActive
                                  && membership.StartDate <= today && membership.EndDateExclusive > today
                                  && membership.EndDateExclusive <= today.AddDays(7)
                              orderby membership.EndDateExclusive, membership.Id
                              select ToDto(membership, member, paid, today))
            .Take(10).ToListAsync(ct);
        var recent = await (from membership in db.Memberships.AsNoTracking()
                            join member in db.Members.AsNoTracking() on membership.MemberId equals member.Id
                            let paid = db.Payments.Where(payment => payment.MembershipId == membership.Id)
                                .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m
                            orderby membership.CreatedAt descending, membership.Id descending
                            select ToDto(membership, member, paid, today))
            .Take(10).ToListAsync(ct);

        return new DashboardDto(activeCount, expiringCount, monthlyCollections, todayVisits,
            series, statuses, expiring, recent);
    }

    public async Task<AnalysisMetrics> GetMetricsAsync(DateOnly today, DateOnly from, DateOnly toInclusive, CancellationToken ct)
    {
        var activeCount = await ActiveMembers(today).CountAsync(ct);
        var expiring = await ExpiringMemberships(today).CountAsync(ct);
        var rangeEnd = toInclusive.AddDays(1);
        var fromUtc = StartOfLocalDayUtc(from);
        var toUtc = StartOfLocalDayUtc(rangeEnd);
        var collections = await db.Payments.AsNoTracking()
            .Where(payment => payment.PaidAt >= fromUtc && payment.PaidAt < toUtc)
            .Select(payment => (decimal?)payment.Amount).SumAsync(ct) ?? 0m;
        var visits = await db.CheckIns.AsNoTracking()
            .CountAsync(checkIn => checkIn.CheckInAt >= fromUtc && checkIn.CheckInAt < toUtc, ct);
        var newMemberships = await db.Memberships.AsNoTracking()
            .CountAsync(membership => membership.CreatedAt >= fromUtc && membership.CreatedAt < toUtc, ct);
        var outstanding = await (from membership in db.Memberships.AsNoTracking()
                                 where membership.CancelledAt == null
                                 select membership.AgreedPrice - (db.Payments
                                     .Where(payment => payment.MembershipId == membership.Id)
                                     .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m))
            .SumAsync(ct);

        return new AnalysisMetrics(from, toInclusive, today, activeCount, expiring, collections,
            visits, newMemberships, outstanding);
    }

    private IQueryable<long> ActiveMembers(DateOnly today) => db.Members.AsNoTracking()
        .Where(member => member.IsActive && db.Memberships.Any(membership => membership.MemberId == member.Id
            && membership.CancelledAt == null && membership.StartDate <= today && today < membership.EndDateExclusive))
        .Select(member => member.Id);

    private IQueryable<long> ExpiringMemberships(DateOnly today) => db.Memberships.AsNoTracking()
        .Where(membership => membership.CancelledAt == null && membership.StartDate <= today
            && membership.EndDateExclusive > today && membership.EndDateExclusive <= today.AddDays(7)
            && db.Members.Any(member => member.Id == membership.MemberId && member.IsActive))
        .Select(membership => membership.Id);

    private static MembershipDto ToDto(GymCore.Domain.Memberships.Membership membership,
        GymCore.Domain.Members.Member member, decimal paid, DateOnly today) =>
            new(membership.Id, membership.MemberId, membership.PlanId, member.FullName,
                membership.PlanNameSnapshot, membership.StartDate, membership.EndDateExclusive,
                membership.AgreedPrice, membership.AgreedPrice - paid,
                membership.CancelledAt != null ? "Cancelled"
                    : membership.StartDate > today ? "Upcoming"
                    : today < membership.EndDateExclusive ? "Active" : "Expired");

    private async Task<decimal> SumPaymentsAsync(DateOnly from, DateOnly toExclusive, CancellationToken ct)
    {
        var fromUtc = StartOfLocalDayUtc(from);
        var toUtc = StartOfLocalDayUtc(toExclusive);
        return await db.Payments.AsNoTracking()
            .Where(payment => payment.PaidAt >= fromUtc && payment.PaidAt < toUtc)
            .Select(payment => (decimal?)payment.Amount).SumAsync(ct) ?? 0m;
    }

    private Task<int> CountVisitsAsync(DateOnly from, DateOnly toExclusive, CancellationToken ct) =>
        db.CheckIns.AsNoTracking().CountAsync(checkIn =>
            checkIn.CheckInAt >= StartOfLocalDayUtc(from) && checkIn.CheckInAt < StartOfLocalDayUtc(toExclusive), ct);

    private static DateTimeOffset StartOfLocalDayUtc(DateOnly date)
    {
        var localMidnight = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localMidnight, Istanbul), TimeSpan.Zero);
    }

    private static TimeZoneInfo FindIstanbulTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time"); }
    }

}
