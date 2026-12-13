using GymCore.Application.Abstractions;

namespace GymCore.Application.Analytics;

public enum AnalysisErrorKind
{
    Authentication,
    RateLimit,
    ServiceUnavailable,
    Connection,
    Unknown
}

public sealed class AnalysisProviderException(AnalysisErrorKind kind, string message) : Exception(message)
{
    public AnalysisErrorKind Kind { get; } = kind;
}

public sealed class EmptyAnalysisException() : InvalidOperationException("No data for analysis.");

public sealed class BusinessAnalysisService(IStatisticsQuery statistics, IClock clock, IBusinessAnalyst analyst)
{
    public Task<AnalysisMetrics> GetMetricsAsync(DateOnly from, DateOnly toInclusive, CancellationToken ct)
    {
        if (toInclusive < from || toInclusive.DayNumber - from.DayNumber + 1 > 365)
            throw new ArgumentOutOfRangeException(nameof(toInclusive), "The local date range must be between 1 and 365 days.");

        return statistics.GetMetricsAsync(clock.Today, from, toInclusive, ct);
    }

    public Task<AnalysisResult> AnalyzeAsync(DateOnly from, DateOnly toInclusive, CancellationToken ct) =>
        AnalyzeAsync(from, toInclusive, null, ct);

    public async Task<AnalysisResult> AnalyzeAsync(DateOnly from, DateOnly toInclusive,
        Action<AnalysisMetrics>? showMetrics, CancellationToken ct)
    {
        var metrics = await GetMetricsAsync(from, toInclusive, ct);
        ct.ThrowIfCancellationRequested();
        showMetrics?.Invoke(metrics);
        if (metrics.ActiveMemberCountToday == 0 && metrics.ExpiringNext7Days == 0 &&
            metrics.CollectionsInRangeTry == 0 && metrics.VisitsInRange == 0 &&
            metrics.NewMembershipsInRange == 0 && metrics.OutstandingBalanceTodayTry == 0)
            throw new EmptyAnalysisException();

        return await analyst.AnalyzeAsync(metrics, ct);
    }
}
