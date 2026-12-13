using GymCore.Application.Dashboard;
using GymCore.Application.Analytics;

namespace GymCore.Application.Abstractions;

public interface IStatisticsQuery
{
    Task<DashboardDto> GetDashboardAsync(DateOnly today, CancellationToken ct);
    Task<AnalysisMetrics> GetMetricsAsync(DateOnly today, DateOnly from, DateOnly toInclusive, CancellationToken ct);
}
