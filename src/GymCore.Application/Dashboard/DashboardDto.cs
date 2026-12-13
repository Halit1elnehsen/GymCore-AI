using GymCore.Application.Memberships;

namespace GymCore.Application.Dashboard;

public sealed record MonthlyCollectionDto(DateOnly MonthStart, decimal Amount);
public sealed record StatusCountDto(string Status, int Count);

public sealed record DashboardDto(
    int ActiveMemberCount,
    int ExpiringCount,
    decimal MonthlyCollections,
    int TodayVisits,
    IReadOnlyList<MonthlyCollectionDto> MonthlySeries,
    IReadOnlyList<StatusCountDto> MembershipStatuses,
    IReadOnlyList<MembershipDto> ExpiringMemberships,
    IReadOnlyList<MembershipDto> RecentMemberships);

