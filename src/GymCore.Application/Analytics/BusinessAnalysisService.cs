using GymCore.Application.Abstractions;

namespace GymCore.Application.Analytics;

public sealed class BusinessAnalysisService(IStatisticsQuery statistics, IClock clock)
{
    public Task<AnalysisMetrics> GetMetricsAsync(DateOnly from, DateOnly toInclusive, CancellationToken ct)
    {
        if (toInclusive < from || toInclusive.DayNumber - from.DayNumber + 1 > 365)
            throw new ArgumentOutOfRangeException(nameof(toInclusive), "The local date range must be between 1 and 365 days.");

        return statistics.GetMetricsAsync(clock.Today, from, toInclusive, ct);
    }
}
