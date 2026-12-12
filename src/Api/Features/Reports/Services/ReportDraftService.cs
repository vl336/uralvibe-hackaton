using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Services;

internal sealed class ReportDraftService(
    HrAssistantDbContext dbContext,
    IAnalyticsAccessProvider access,
    TimeProvider timeProvider) : IReportDraftCreator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<string?> CreateDraftAsync(
        Guid conversationId,
        string runId,
        string ownerId,
        string resultId,
        string formattedAnswer,
        string? suggestedReportTitle,
        ChartSpec? primaryChartSpec,
        QueryDataSet dataSet,
        CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var existingId = await dbContext.Reports
            .AsNoTracking()
            .Where(r => r.ResultId == resultId && r.OwnerId == ownerId && r.AccessScope == scopeKey)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingId is not null)
        {
            return existingId;
        }

        var now = timeProvider.GetUtcNow();
        var reportId = $"rpt_{Guid.NewGuid():N}";
        var title = string.IsNullOrWhiteSpace(suggestedReportTitle)
            ? "Аналитический отчёт"
            : suggestedReportTitle.Trim();

        var viewMode = primaryChartSpec is null ? "table" : "chart";
        var viewConfig = new ReportViewConfig(
            dataSet.DataSetId,
            viewMode,
            dataSet.Columns,
            [],
            []);

        var chartSpecJson = primaryChartSpec is not null
            ? JsonSerializer.Serialize(primaryChartSpec, JsonOptions)
            : null;

        var dataScopeJson = JsonSerializer.Serialize(
            new ReportDataScope(dataSet.SourceId, "synthetic"),
            JsonOptions);

        var report = new Report
        {
            Id = reportId,
            OwnerId = ownerId,
            AccessScope = scopeKey,
            Title = title,
            Status = "draft",
            ConversationId = conversationId,
            SourceRunId = runId,
            ResultId = resultId,
            SuggestedTitle = title,
            SourceText = formattedAnswer,
            ViewMode = viewMode,
            ChartSpec = chartSpecJson,
            ViewConfig = JsonSerializer.Serialize(viewConfig, JsonOptions),
            DataScope = dataScopeJson,
            Version = 1,
            CreatedAt = now.UtcDateTime,
            UpdatedAt = now
        };

        var template = new ReportTemplate
        {
            Id = $"tpl_{Guid.NewGuid():N}",
            ReportId = reportId,
            DataSetId = dataSet.DataSetId,
            SourceId = dataSet.SourceId,
            Sql = dataSet.RefreshPlan ?? dataSet.Sql,
            ChartSpec = chartSpecJson,
            CreatedAt = now
        };

        var snapshot = new ReportSnapshot
        {
            Id = $"snp_{Guid.NewGuid():N}",
            ReportId = reportId,
            SnapshotNo = 1,
            ColumnsJson = JsonSerializer.Serialize(dataSet.Columns, JsonOptions),
            RowsJson = JsonSerializer.Serialize(dataSet.Rows, JsonOptions),
            Truncated = dataSet.Truncated,
            Sql = dataSet.Sql,
            CreatedAt = now
        };

        dbContext.Reports.Add(report);
        dbContext.ReportTemplates.Add(template);
        dbContext.ReportSnapshots.Add(snapshot);

        await dbContext.SaveChangesAsync(cancellationToken);
        return reportId;
    }
}
