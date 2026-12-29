using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Attendance;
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
        var todayVisits = await CountVisitsAsync(today, tomorrow, ct);

        var weekStart = today.AddDays(-6);
        var weeklyRows = await db.CheckIns.AsNoTracking()
            .Where(checkIn => checkIn.CheckInAt >= StartOfLocalDayUtc(weekStart)
                && checkIn.CheckInAt < StartOfLocalDayUtc(tomorrow))
            .Select(checkIn => checkIn.CheckInAt)
            .ToListAsync(ct);
        var weeklyCounts = weeklyRows
            .Select(timestamp => TimeZoneInfo.ConvertTime(timestamp, Istanbul))
            .GroupBy(timestamp => DateOnly.FromDateTime(timestamp.DateTime))
            .ToDictionary(group => group.Key, group => group.Count());
        var weeklyVisits = Enumerable.Range(0, 7)
            .Select(offset => weekStart.AddDays(offset))
            .Select(date => new DailyVisitCountDto(date, weeklyCounts.GetValueOrDefault(date)))
            .ToArray();

        var recentVisits = await (from checkIn in db.CheckIns.AsNoTracking()
                                  join membership in db.Memberships.AsNoTracking().Include(m => m.Freezes) on checkIn.MembershipId equals membership.Id
                                  join member in db.Members.AsNoTracking() on membership.MemberId equals member.Id
                                  orderby checkIn.CheckInAt descending, checkIn.Id descending
                                  select new VisitDto(checkIn.Id, checkIn.MembershipId, member.Id,
                                      member.FullName, checkIn.CheckInAt, checkIn.CheckOutAt))
            .Take(4).ToListAsync(ct);

        var peakStart = today.AddDays(-29);
        var peakRows = await db.CheckIns.AsNoTracking()
            .Where(checkIn => checkIn.CheckInAt >= StartOfLocalDayUtc(peakStart)
                && checkIn.CheckInAt < StartOfLocalDayUtc(tomorrow))
            .Select(checkIn => checkIn.CheckInAt)
            .ToListAsync(ct);
        var visitsByHour = new int[24];
        foreach (var timestamp in peakRows)
            visitsByHour[TimeZoneInfo.ConvertTime(timestamp, Istanbul).Hour]++;
        var peakHour = Enumerable.Range(0, 24)
            .Select(hour => new
            {
                Hour = hour,
                Count = visitsByHour[hour] + visitsByHour[(hour + 1) % 24]
            })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Hour)
            .First();
        var peakVisitWindow = new PeakVisitWindowDto(peakHour.Hour, peakHour.Count, peakRows.Count) { HourlyCounts = visitsByHour };

        var sixMonthsUtcStart = StartOfLocalDayUtc(sixMonthsStart);
        var nextMonthUtcStart = StartOfLocalDayUtc(nextMonth);
        var paymentRows = await db.Payments.AsNoTracking()
            .Where(payment => payment.PaidAt >= sixMonthsUtcStart && payment.PaidAt < nextMonthUtcStart)
            .Select(payment => new { payment.PaidAt, payment.Amount })
            .ToListAsync(ct);
        var totalsByMonth = paymentRows
            .GroupBy(row =>
            {
                var local = TimeZoneInfo.ConvertTime(row.PaidAt, Istanbul);
                return new DateOnly(local.Year, local.Month, 1);
            })
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        var series = new List<MonthlyCollectionDto>(6);
        for (var month = sixMonthsStart; month <= monthStart; month = month.AddMonths(1))
            series.Add(new MonthlyCollectionDto(month, totalsByMonth.GetValueOrDefault(month, 0m)));
        var monthlyCollections = totalsByMonth.GetValueOrDefault(monthStart, 0m);

        var statusCounts = await db.Memberships.AsNoTracking().Include(m => m.Freezes)
            .GroupBy(row => row.CancelledAt != null ? "Cancelled"
                : row.StartDate > today ? "Upcoming"
                : row.Freezes.Any(f => f.StartDate <= today && today < f.EndDateExclusive && (f.ReleasedOn == null || today < f.ReleasedOn)) ? "Frozen"
                : today < row.EndDateExclusive ? "Active" : "Expired")
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Status, item => item.Count, ct);
        var statuses = new[]
        {
            new StatusCountDto("Cancelled", statusCounts.GetValueOrDefault("Cancelled", 0)),
            new StatusCountDto("Upcoming", statusCounts.GetValueOrDefault("Upcoming", 0)),
            new StatusCountDto("Frozen", statusCounts.GetValueOrDefault("Frozen", 0)),
            new StatusCountDto("Active", statusCounts.GetValueOrDefault("Active", 0)),
            new StatusCountDto("Expired", statusCounts.GetValueOrDefault("Expired", 0))
        };
        var expiring = await (from membership in db.Memberships.AsNoTracking().Include(m => m.Freezes)
                              join member in db.Members.AsNoTracking() on membership.MemberId equals member.Id
                              let paid = db.Payments.Where(payment => payment.MembershipId == membership.Id)
                                  .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m
                              where membership.CancelledAt == null && !membership.Freezes.Any(f => f.StartDate <= today && today < f.EndDateExclusive && (f.ReleasedOn == null || today < f.ReleasedOn)) && member.IsActive
                                  && membership.StartDate <= today && membership.EndDateExclusive > today
                                  && membership.EndDateExclusive <= today.AddDays(7)
                              orderby membership.EndDateExclusive, membership.Id
                              select ToDto(membership, member, paid, today))
            .Take(10).ToListAsync(ct);
        var recent = await (from membership in db.Memberships.AsNoTracking().Include(m => m.Freezes)
                            join member in db.Members.AsNoTracking() on membership.MemberId equals member.Id
                            let paid = db.Payments.Where(payment => payment.MembershipId == membership.Id)
                                .Select(payment => (decimal?)payment.Amount).Sum() ?? 0m
                            orderby membership.CreatedAt descending, membership.Id descending
                            select ToDto(membership, member, paid, today))
            .Take(10).ToListAsync(ct);

        return new DashboardDto(activeCount, expiringCount, monthlyCollections, todayVisits,
            series, statuses, expiring, recent, weeklyVisits, recentVisits, peakVisitWindow);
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
        var newMemberships = await db.Memberships.AsNoTracking().Include(m => m.Freezes)
            .CountAsync(membership => membership.CreatedAt >= fromUtc && membership.CreatedAt < toUtc, ct);
        var outstanding = await (from membership in db.Memberships.AsNoTracking().Include(m => m.Freezes)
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
            && membership.CancelledAt == null && !membership.Freezes.Any(f => f.StartDate <= today && today < f.EndDateExclusive && (f.ReleasedOn == null || today < f.ReleasedOn)) && membership.StartDate <= today && today < membership.EndDateExclusive))
        .Select(member => member.Id);

    private IQueryable<long> ExpiringMemberships(DateOnly today) => db.Memberships.AsNoTracking().Include(m => m.Freezes)
        .Where(membership => membership.CancelledAt == null && !membership.Freezes.Any(f => f.StartDate <= today && today < f.EndDateExclusive && (f.ReleasedOn == null || today < f.ReleasedOn)) && membership.StartDate <= today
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
                    : membership.IsFrozenOn(today) ? "Frozen"
                    : today < membership.EndDateExclusive ? "Active" : "Expired");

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
