using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Attendance;
using GymCore.Application.Dashboard;
using GymCore.Application.Memberships;
using GymCore.Application.Reports;
using GymCore.Infrastructure.Reports;

namespace GymCore.UnitTests;

public sealed class GymReportServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public async Task GeneratesPdfFromSelectedRangeAndClockSnapshot()
    {
        var query = new RecordingStatisticsQuery();
        var generator = new StubDocumentGenerator();
        var service = new GymReportService(query, new FixedClock(Today), generator);
        var from = Today.AddDays(-30);
        var expected = new byte[] { 0x25, 0x50, 0x44, 0x46 };

        var result = await service.GenerateSummaryPdfAsync(from, Today, CancellationToken.None);

        Assert.Equal(expected, result);
        Assert.Equal((Today, from, Today), query.RequestedRange);
        Assert.Same(query.ReturnedMetrics, generator.ReceivedMetrics);
    }

    [Fact]
    public async Task RejectsReversedRangeBeforeReadingDatabaseOrGeneratingPdf()
    {
        var query = new RecordingStatisticsQuery();
        var generator = new StubDocumentGenerator();
        var service = new GymReportService(query, new FixedClock(Today), generator);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GenerateSummaryPdfAsync(Today, Today.AddDays(-1), CancellationToken.None));

        Assert.Null(query.RequestedRange);
        Assert.Null(generator.ReceivedMetrics);
    }

    [Fact]
    public async Task CancellationBeforeQueryProducesNoPdf()
    {
        var query = new RecordingStatisticsQuery();
        var generator = new StubDocumentGenerator();
        var service = new GymReportService(query, new FixedClock(Today), generator);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GenerateSummaryPdfAsync(Today.AddDays(-1), Today, cancellation.Token));

        Assert.Null(query.RequestedRange);
        Assert.Null(generator.ReceivedMetrics);
    }

    [Fact]
    public void QuestPdfGeneratorReturnsPdfDocumentForEmptyMetrics()
    {
        var metrics = new AnalysisMetrics(Today, Today, Today, 0, 0, 0m, 0, 0, 0m);

        var pdf = new QuestPdfGymReportDocumentGenerator().GenerateSummaryPdf(metrics);

        Assert.True(pdf.Length > 1_000);
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
    }

    private sealed class FixedClock(DateOnly today) : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        public DateOnly Today { get; } = today;
    }

    private sealed class StubDocumentGenerator : IGymReportDocumentGenerator
    {
        public AnalysisMetrics? ReceivedMetrics { get; private set; }

        public byte[] GenerateSummaryPdf(AnalysisMetrics metrics)
        {
            ReceivedMetrics = metrics;
            return [0x25, 0x50, 0x44, 0x46];
        }
    }

    private sealed class RecordingStatisticsQuery : IStatisticsQuery
    {
        public (DateOnly Today, DateOnly From, DateOnly ToInclusive)? RequestedRange { get; private set; }
        public AnalysisMetrics? ReturnedMetrics { get; private set; }
        public AnalysisMetrics Result { get; } = new(Today.AddDays(-30), Today, Today, 14, 2, 1250m, 9, 3, 380m);

        public Task<DashboardDto> GetDashboardAsync(DateOnly today, CancellationToken ct) =>
            Task.FromResult(new DashboardDto(0, 0, 0m, 0,
                Array.Empty<MonthlyCollectionDto>(), Array.Empty<StatusCountDto>(),
                Array.Empty<MembershipDto>(), Array.Empty<MembershipDto>(),
                Array.Empty<DailyVisitCountDto>(), Array.Empty<VisitDto>(), new PeakVisitWindowDto(0, 0, 0)));

        public Task<AnalysisMetrics> GetMetricsAsync(DateOnly today, DateOnly from, DateOnly toInclusive, CancellationToken ct)
        {
            RequestedRange = (today, from, toInclusive);
            ReturnedMetrics = Result with { Today = today, From = from, ToInclusive = toInclusive };
            return Task.FromResult(ReturnedMetrics);
        }
    }
}
