using GymCore.Application.Abstractions;
using GymCore.Application.Reports;
using GymCore.Infrastructure.Persistence;
using GymCore.Infrastructure.Reports;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class GymReportTests(PostgresFixture fixture)
{
    [Fact]
    public async Task GeneratesSummaryPdfFromPostgreSqlTestDatabaseMetrics()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = new EfStatisticsQuery(fixture.CreateContext());
        var service = new GymReportService(query, new FixedClock(today), new QuestPdfGymReportDocumentGenerator());

        var pdf = await service.GenerateSummaryPdfAsync(today.AddDays(-30), today, CancellationToken.None);

        Assert.True(pdf.Length > 1_000);
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));
    }

    private sealed class FixedClock(DateOnly today) : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
        public DateOnly Today { get; } = today;
    }
}
