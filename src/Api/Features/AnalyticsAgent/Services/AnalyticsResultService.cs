using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AnalyticsResultService(AnalyticsResultRepository repository, LocalWorkspace workspace)
{
    public async Task<CompletedResponse> SaveAsync(AiAgentResult result, CancellationToken cancellationToken)
    {
        var formatted = ChartAnswerFormatter.Format(result.Answer, result.DataSets);
        var saved = new AnalyticsResult
        {
            Id = $"res_{Guid.NewGuid():N}",
            OwnerId = workspace.OwnerId,
            SuggestedReportTitle = formatted.SuggestedReportTitle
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
        return new CompletedResponse(
            saved.Id, formatted.Answer, result.NeedsClarification, result.ExecutedSql, charts, saved.SuggestedReportTitle);
    }
}
