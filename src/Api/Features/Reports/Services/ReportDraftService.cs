using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Services;

internal sealed class ReportDraftService(
    HrAssistantDbContext dbContext,
    TimeProvider timeProvider) : IReportDraftCreator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<string?> CreateDraftFromRunAsync(
        string conversationId,
        string runId,
        string ownerId,
        string resultId,
        string formattedAnswer,
        string? suggestedReportTitle,
        AiAgentResult result,
        ChartSpec? primaryChartSpec,
        QueryDataSet? primaryDataSet,
        CancellationToken cancellationToken)
    {
        if (result.NeedsClarification || result.DataSets.Count == 0)
        {
            return null;
        }

        var existingId = await dbContext.Reports
            .AsNoTracking()
            .Where(r => r.SourceRunId == runId)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingId is not null)
        {
            return existingId;
        }

        var targetDataSet = primaryDataSet
            ?? result.DataSets.LastOrDefault(ds => ds.Rows.Count > 0)
            ?? result.DataSets[^1];

        var executedSql = !string.IsNullOrWhiteSpace(targetDataSet.Sql)
            ? targetDataSet.Sql
            : result.ExecutedSql.LastOrDefault() ?? string.Empty;

        var now = timeProvider.GetUtcNow();
        var reportId = $"rpt_{Guid.NewGuid():N}";
        var title = string.IsNullOrWhiteSpace(suggestedReportTitle)
            ? "Аналитический отчёт"
            : suggestedReportTitle.Trim();

        var viewConfig = new ReportViewConfig(
            targetDataSet.DataSetId,
            "text",
            targetDataSet.Columns,
            [],
            []);

        var chartSpecJson = primaryChartSpec is not null
            ? JsonSerializer.Serialize(primaryChartSpec, JsonOptions)
            : null;

        var dataScopeJson = JsonSerializer.Serialize(
            new ReportDataScope(targetDataSet.SourceId, "synthetic"),
            JsonOptions);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var report = new Report
        {
            Id = reportId,
            OwnerId = ownerId,
            Title = title,
            Status = "draft",
            ConversationId = conversationId,
            SourceRunId = runId,
            ResultId = resultId,
            SuggestedTitle = title,
            SourceText = formattedAnswer,
            ViewMode = "text",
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
            DataSetId = targetDataSet.DataSetId,
            SourceId = targetDataSet.SourceId,
            Sql = executedSql,
            ChartSpec = chartSpecJson,
            CreatedAt = now
        };

        var snapshot = new ReportSnapshot
        {
            Id = $"snp_{Guid.NewGuid():N}",
            ReportId = reportId,
            SnapshotNo = 1,
            ColumnsJson = JsonSerializer.Serialize(targetDataSet.Columns, JsonOptions),
            RowsJson = JsonSerializer.Serialize(targetDataSet.Rows, JsonOptions),
            Truncated = targetDataSet.Truncated,
            Sql = executedSql,
            CreatedAt = now
        };

        dbContext.Reports.Add(report);
        dbContext.ReportTemplates.Add(template);
        dbContext.ReportSnapshots.Add(snapshot);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return reportId;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return await dbContext.Reports
                .AsNoTracking()
                .Where(r => r.SourceRunId == runId)
                .Select(r => r.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
