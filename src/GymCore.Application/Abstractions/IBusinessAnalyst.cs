using GymCore.Application.Analytics;

namespace GymCore.Application.Abstractions;

public interface IBusinessAnalyst
{
    Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct);
}
