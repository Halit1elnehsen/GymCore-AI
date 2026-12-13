namespace GymCore.Application.Analytics;

public sealed record AnalysisMetrics(
    DateOnly From,
    DateOnly ToInclusive,
    DateOnly Today,
    int ActiveMemberCountToday,
    int ExpiringNext7Days,
    decimal CollectionsInRangeTry,
    int VisitsInRange,
    int NewMembershipsInRange,
    decimal OutstandingBalanceTodayTry);

public sealed record AnalysisResult(
    string Summary,
    IReadOnlyList<string> Findings,
    IReadOnlyList<string> Recommendations,
    string Limitations);
