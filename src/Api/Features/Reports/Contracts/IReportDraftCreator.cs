using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Reports.Contracts;

public interface IReportDraftCreator
{
    Task<string?> CreateDraftAsync(
        Guid conversationId,
        string runId,
        string ownerId,
        string resultId,
        string formattedAnswer,
        string? suggestedReportTitle,
        IReadOnlyList<ChartResponse> charts,
        QueryDataSet dataSet,
        IReadOnlyList<string> chartSql,
        CancellationToken cancellationToken);
}
