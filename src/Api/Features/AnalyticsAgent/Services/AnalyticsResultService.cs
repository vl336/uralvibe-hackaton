using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AnalyticsResultService(ConversationRepository conversations)
{
    public async Task<CompletedResponse> SaveAsync(
        Conversation conversation, string question, AiAgentResult result, CancellationToken cancellationToken)
    {
        var formatted = ChartAnswerFormatter.Format(result.Answer, result.DataSets);
        var saved = new AnalyticsResult
        {
            Id = $"res_{Guid.NewGuid():N}",
            OwnerId = conversation.OwnerId.ToString(),
            SuggestedReportTitle = formatted.SuggestedReportTitle
        };
        var charts = BindCharts(saved, formatted.Charts);
        var entry = new ConversationEntry
        {
            Question = question,
            Answer = formatted.HistoryAnswer,
            NeedsClarification = result.NeedsClarification,
            ExecutedSql = result.ExecutedSql.ToArray(),
            ResultId = saved.Id,
            Result = saved
        };
        await conversations.AppendAsync(conversation, entry, cancellationToken);
        return new CompletedResponse(conversation.Id, saved.Id, formatted.Answer, result.NeedsClarification,
            result.ExecutedSql, charts, saved.SuggestedReportTitle);
    }

    private static List<ChartResponse> BindCharts(AnalyticsResult saved, IReadOnlyList<BoundChart> bindings)
    {
        var charts = new List<ChartResponse>(bindings.Count);
        foreach (var (spec, dataSet) in bindings)
        {
            var chartId = $"ch_{Guid.NewGuid():N}";
            saved.ResultCharts.Add(new ResultChart
            {
                Id = chartId,
                ResultId = saved.Id,
                DataSetId = dataSet.DataSetId,
                Position = charts.Count,
                ChartSpec = JsonSerializer.Serialize(spec, JsonSerializerOptions.Web),
                SourceId = dataSet.SourceId,
                Sql = dataSet.Sql
            });
            charts.Add(new ChartResponse(chartId, spec, ChartData.From(dataSet)));
        }

        return charts;
    }
}
