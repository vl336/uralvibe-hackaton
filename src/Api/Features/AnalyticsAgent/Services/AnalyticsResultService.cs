using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Conversations.Contracts;
using HrAssistant.Features.Reports.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AnalyticsResultService(
    AnalyticsResultRepository repository,
    IConversationService conversationService,
    IReportDraftCreator reportDraftCreator)
{
    public async Task<CompletedResponse> SaveAsync(
        string conversationId,
        string runId,
        string ownerId,
        string question,
        AiAgentResult result,
        CancellationToken cancellationToken)
    {
        var formatted = ChartAnswerFormatter.Format(result.Answer, result.DataSets);
        var suggestedTitle = formatted.SuggestedReportTitle
            ?? (!result.NeedsClarification && result.DataSets.Count > 0 ? BuildFallbackTitle(question) : null);

        var saved = new AnalyticsResult
        {
            Id = $"res_{Guid.NewGuid():N}",
            OwnerId = ownerId,
            SuggestedReportTitle = suggestedTitle
        };

        var charts = new List<ChartResponse>(formatted.Charts.Count);
        foreach (var (spec, dataSet) in formatted.Charts)
        {
            var chartId = $"ch_{Guid.NewGuid():N}";
            saved.ResultCharts.Add(new ResultChart
            {
                Id = chartId,
                ResultId = saved.Id,
                DataSetId = dataSet.DataSetId,
                ChartSpec = JsonSerializer.Serialize(spec, JsonSerializerOptions.Web),
                SourceId = dataSet.SourceId,
                Sql = dataSet.Sql
            });
            charts.Add(new ChartResponse(chartId, spec, ChartData.From(dataSet)));
        }

        await repository.SaveAsync(saved, cancellationToken);

        await conversationService.CompleteRunAsync(
            runId,
            formatted.Answer,
            result.NeedsClarification,
            saved.Id,
            cancellationToken);

        ChartSpec? primaryChartSpec = null;
        QueryDataSet? primaryDataSet = null;
        string? reportId = null;

        if (!result.NeedsClarification && result.DataSets.Count > 0)
        {
            if (formatted.Charts.Count > 0)
            {
                primaryChartSpec = formatted.Charts[0].ChartSpec;
                primaryDataSet = formatted.Charts[0].DataSet;
            }
            else
            {
                primaryDataSet = result.DataSets.LastOrDefault(ds => ds.Rows.Count > 0) ?? result.DataSets[^1];
            }

            reportId = await reportDraftCreator.CreateDraftFromRunAsync(
                conversationId,
                runId,
                ownerId,
                saved.Id,
                formatted.Answer,
                suggestedTitle,
                result,
                primaryChartSpec,
                primaryDataSet,
                cancellationToken);
        }

        return new CompletedResponse(
            saved.Id,
            formatted.Answer,
            result.NeedsClarification,
            result.ExecutedSql,
            charts,
            suggestedTitle,
            conversationId,
            runId,
            reportId,
            primaryDataSet?.DataSetId,
            primaryChartSpec);
    }

    private static string BuildFallbackTitle(string question)
    {
        const int maxLen = 120;
        var normalized = string.Join(' ', question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "Аналитический отчёт";
        }

        return normalized.Length <= maxLen
            ? normalized
            : normalized[..(maxLen - 1)].TrimEnd() + "…";
    }
}
