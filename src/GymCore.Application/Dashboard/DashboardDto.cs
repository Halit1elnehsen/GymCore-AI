using GymCore.Application.Memberships;
using GymCore.Application.Attendance;

namespace GymCore.Application.Dashboard;

public sealed record MonthlyCollectionDto(DateOnly MonthStart, decimal Amount);
public sealed record StatusCountDto(string Status, int Count);
public sealed record DailyVisitCountDto(DateOnly Date, int Count);
public sealed record PeakVisitWindowDto(int StartHour, int VisitCount, int TotalVisits)
{
    public IReadOnlyList<int> HourlyCounts { get; init; } = [];
    public int PercentOfVisits => TotalVisits == 0 ? 0 : (int)Math.Round(VisitCount * 100d / TotalVisits, MidpointRounding.AwayFromZero);
}

public sealed record DashboardDto(
    int ActiveMemberCount,
    int ExpiringCount,
    decimal MonthlyCollections,
    int TodayVisits,
    IReadOnlyList<MonthlyCollectionDto> MonthlySeries,
    IReadOnlyList<StatusCountDto> MembershipStatuses,
    IReadOnlyList<MembershipDto> ExpiringMemberships,
    IReadOnlyList<MembershipDto> RecentMemberships,
    IReadOnlyList<DailyVisitCountDto> WeeklyVisits,
    IReadOnlyList<VisitDto> RecentVisits,
    PeakVisitWindowDto PeakVisitWindow);

