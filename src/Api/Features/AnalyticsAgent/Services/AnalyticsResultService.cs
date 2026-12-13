using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.Contracts;
using Microsoft.EntityFrameworkCore;
using HrAssistant.Data.Contexts;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AnalyticsResultService(
    ConversationRepository conversations,
    AnswerCacheRepository cache,
    IReportDraftCreator reportDraftCreator,
    ICurrentUserContext user,
    HrAssistantDbContext db)
{
    public async Task<CompletedResponse> SaveAsync(
        Conversation conversation, AnalyticsRun run, string question, AiAgentResult result, CancellationToken cancellationToken)
    {
        var formatted = ChartAnswerFormatter.Format(result.Answer, result.DataSets);
        var saved = new AnalyticsResult
        {
            Id = $"res_{Guid.NewGuid():N}",
            OwnerId = conversation.OwnerId.ToString(),
            AccessScope = conversation.AccessScope,
            DashboardDataJson = !result.NeedsClarification && result.DataSets.Count > 0
                ? JsonSerializer.Serialize(result.DataSets.Select(CachedDataSet.From), JsonSerializerOptions.Web)
                : null,
            SuggestedReportTitle = formatted.SuggestedReportTitle
                ?? (!result.NeedsClarification && result.DataSets.Count > 0 ? ReportTitleFormatter.FromQuestion(question) : null)
        };
        var charts = BindCharts(saved, formatted.Charts);
        var entry = new ConversationEntry
        {
            Question = question,
            Answer = formatted.HistoryAnswer,
            NeedsClarification = result.NeedsClarification,
            ClarificationOptions = result.NeedsClarification ? result.ClarificationOptions.ToArray() : [],
            ExecutedSql = result.ExecutedSql.ToArray(),
            ResultId = saved.Id,
            Result = saved
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        run.Result = saved;
        run.Status = result.NeedsClarification ? "needs_clarification" : "completed";
        await conversations.AppendAsync(conversation, entry, cancellationToken);

        var primaryChart = formatted.Charts.FirstOrDefault();
        var primaryDataSet = primaryChart?.DataSet
            ?? result.DataSets
                .Where(dataSet => dataSet.Rows.Count > 0)
                .OrderBy(dataSet => dataSet.Rows.Count > 1)
                .LastOrDefault()
            ?? result.DataSets.LastOrDefault();
        string? reportId = null;
        if (!result.NeedsClarification && primaryDataSet is not null)
        {
            reportId = await reportDraftCreator.CreateDraftAsync(conversation.Id, run.Id, saved.OwnerId, saved.Id,
                formatted.Answer, saved.SuggestedReportTitle, charts, primaryDataSet,
                formatted.Charts.Select(chart => chart.DataSet.Sql).ToArray(), cancellationToken);
        }

        var usage = conversations.Finish(run);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await cache.PublishAsync(cancellationToken);
        return new CompletedResponse(conversation.Id, saved.Id, formatted.Answer, result.NeedsClarification,
            user.CanViewSql ? result.ExecutedSql : [], charts, saved.SuggestedReportTitle, run.Id, reportId,
            primaryDataSet?.DataSetId, primaryChart?.ChartSpec, usage, run.DurationMs, run.TypicalQuestionId, run.CacheHit,
            entry.ClarificationOptions.Length > 0 ? entry.ClarificationOptions : null);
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
                Sql = dataSet.RefreshPlan ?? dataSet.Sql
            });
            charts.Add(new ChartResponse(chartId, spec, ChartData.From(dataSet)));
        }

        return charts;
    }
}
