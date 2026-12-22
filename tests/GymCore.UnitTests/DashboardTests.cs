using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Dashboard;
using GymCore.Application.Memberships;

namespace GymCore.UnitTests;

public sealed class DashboardTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Fact]
    public async Task DashboardUsesSalonLocalTodayFromClock()
    {
        var query = new RecordingStatisticsQuery();
        var service = new DashboardService(query, new FixedClock(Today));

        await service.GetAsync(CancellationToken.None);

        Assert.Equal(Today, query.DashboardToday);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(365)]
    public async Task AnalysisRejectsReverseOrLongerThan365DayRanges(int dayOffset)
    {
        var query = new RecordingStatisticsQuery();
        var service = new BusinessAnalysisService(query, new FixedClock(Today), new StubAnalyst());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GetMetricsAsync(Today, Today.AddDays(dayOffset), CancellationToken.None));
        Assert.False(query.MetricsCalled);
    }

    [Fact]
    public async Task AnalysisAcceptsOneTo365InclusiveDaysAndUsesClockToday()
    {
        var query = new RecordingStatisticsQuery();
        var service = new BusinessAnalysisService(query, new FixedClock(Today), new StubAnalyst());

        var metrics = await service.GetMetricsAsync(Today.AddDays(-364), Today, CancellationToken.None);

        Assert.True(query.MetricsCalled);
        Assert.Equal(Today, metrics.Today);
        Assert.Equal(Today.AddDays(-364), metrics.From);
        Assert.Equal(Today, metrics.ToInclusive);
    }

    [Fact]
    public async Task AnalysisSendsExactlyThePreviewedSnapshot()
    {
        var query = new RecordingStatisticsQuery { ActiveMembers = 2 };
        var analyst = new CountingAnalyst();
        var service = new BusinessAnalysisService(query, new FixedClock(Today), analyst);
        AnalysisMetrics? preview = null;

        await service.AnalyzeAsync(Today.AddDays(-29), Today, metrics => preview = metrics, CancellationToken.None);

        Assert.Equal(1, query.MetricsCalls);
        Assert.Equal(1, analyst.Calls);
        Assert.NotNull(preview);
        Assert.Same(preview, analyst.Received);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(5, 20, 25)]
    [InlineData(1, 6, 17)]
    public void PeakVisitWindowReportsShareOfObservedVisits(int peak, int total, int expectedPercent)
    {
        var window = new PeakVisitWindowDto(19, peak, total);

        Assert.Equal(expectedPercent, window.PercentOfVisits);
    }

    [Fact]
    public async Task EmptyMetricsDoNotCallAnalyst()
    {
        var query = new RecordingStatisticsQuery();
        var analyst = new CountingAnalyst();
        var service = new BusinessAnalysisService(query, new FixedClock(Today), analyst);
        await Assert.ThrowsAsync<EmptyAnalysisException>(() => service.AnalyzeAsync(Today, Today, CancellationToken.None));
        Assert.Equal(0, analyst.Calls);
    }

    private sealed class FixedClock(DateOnly today) : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
        public DateOnly Today { get; } = today;
    }

    private sealed class StubAnalyst : IBusinessAnalyst
    {
        public Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct) =>
            Task.FromResult(new AnalysisResult("summary", [], [], "limitations"));
    }

    private sealed class CountingAnalyst : IBusinessAnalyst
    {
        public int Calls { get; private set; }
        public AnalysisMetrics? Received { get; private set; }
        public Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct)
        {
            Received = metrics;
            Calls++;
            return Task.FromResult(new AnalysisResult("summary", [], [], "limitations"));
        }
    }

    private sealed class RecordingStatisticsQuery : IStatisticsQuery
    {
        public DateOnly? DashboardToday { get; private set; }
        public bool MetricsCalled => MetricsCalls != 0;
        public int ActiveMembers { get; init; }
        public int MetricsCalls { get; private set; }

        public Task<DashboardDto> GetDashboardAsync(DateOnly today, CancellationToken ct)
        {
            DashboardToday = today;
            return Task.FromResult(new DashboardDto(0, 0, 0m, 0,
                Array.Empty<MonthlyCollectionDto>(), Array.Empty<StatusCountDto>(),
                Array.Empty<MembershipDto>(), Array.Empty<MembershipDto>(),
                Array.Empty<DailyVisitCountDto>(), Array.Empty<GymCore.Application.Attendance.VisitDto>(),
                new PeakVisitWindowDto(0, 0, 0)));
        }

        public Task<AnalysisMetrics> GetMetricsAsync(DateOnly today, DateOnly from, DateOnly toInclusive, CancellationToken ct)
        {
            MetricsCalls++;
            return Task.FromResult(new AnalysisMetrics(from, toInclusive, today, ActiveMembers, 0, 0m, 0, 0, 0m));
        }
    }
}
