using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Reports.Contracts;

public interface IReportDraftCreator
{
    Task<string?> CreateDraftFromRunAsync(
        string conversationId,
        string runId,
        string ownerId,
        string resultId,
        string formattedAnswer,
        string? suggestedReportTitle,
        AiAgentResult result,
        ChartSpec? primaryChartSpec,
        QueryDataSet? primaryDataSet,
        CancellationToken cancellationToken);
}
