using GymCore.Application.Abstractions;

namespace GymCore.Application.Reports;

public sealed class GymReportService(
    IStatisticsQuery statistics,
    IClock clock,
    IGymReportDocumentGenerator documentGenerator)
{
    public async Task<byte[]> GenerateSummaryPdfAsync(
        DateOnly from,
        DateOnly toInclusive,
        CancellationToken ct)
    {
        if (from > toInclusive)
            throw new ArgumentOutOfRangeException(nameof(from), "Rapor başlangıç tarihi bitiş tarihinden sonra olamaz.");

        ct.ThrowIfCancellationRequested();
        var metrics = await statistics.GetMetricsAsync(clock.Today, from, toInclusive, ct);
        ct.ThrowIfCancellationRequested();
        return documentGenerator.GenerateSummaryPdf(metrics);
    }
}
