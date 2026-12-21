using GymCore.Application.Analytics;

namespace GymCore.Application.Reports;

public interface IGymReportDocumentGenerator
{
    byte[] GenerateSummaryPdf(AnalysisMetrics metrics);
}
