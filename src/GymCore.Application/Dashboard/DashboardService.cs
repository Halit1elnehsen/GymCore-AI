using GymCore.Application.Abstractions;

namespace GymCore.Application.Dashboard;

public sealed class DashboardService(IStatisticsQuery statistics, IClock clock)
{
    public Task<DashboardDto> GetAsync(CancellationToken ct) => statistics.GetDashboardAsync(clock.Today, ct);
}
