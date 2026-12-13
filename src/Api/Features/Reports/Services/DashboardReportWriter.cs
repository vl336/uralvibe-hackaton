using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.Repositories;

namespace HrAssistant.Features.Reports.Services;

internal sealed class DashboardReportWriter(
    ReportRepository reports,
    IReportConversationReader conversations,
    IReportAccessPolicy access,
    TimeProvider clock) : IDashboardReportWriter
{
    public async Task<DashboardReport> PrepareAsync(
        Guid conversationId,
        string[] resultIds,
        string fallbackTitle,
        string? reportId,
        long? reportVersion,
        ReportViewConfig? viewConfig,
        CancellationToken cancellationToken)
    {
        var report = await reports.FindForDashboardAsync(conversationId, reportId, resultIds, cancellationToken);
        if (report is null)
        {
            if (reportId is not null)
            {
                throw new AgentException("Выберите свой отчёт из текущего диалога.", StatusCodes.Status400BadRequest);
            }

            return await CreateTextReportAsync(conversationId, resultIds[0], fallbackTitle, cancellationToken);
        }

        if (!(await access.EvaluateAsync(report, cancellationToken)).Capabilities.CanEdit)
        {
            throw new AgentException("Нет доступа к отчёту.", StatusCodes.Status403Forbidden);
        }

        if (reportVersion is not null && reportVersion != report.Version)
        {
            throw new AgentException("Отчёт уже изменён. Откройте актуальную версию.", StatusCodes.Status409Conflict);
        }

        if (report.Status == "draft")
        {
            if (viewConfig is not null)
            {
                await ApplyViewAsync(report, viewConfig, cancellationToken);
            }

            ReportRepository.MarkSaved(report, clock.GetUtcNow());
        }

        return new DashboardReport(report.Id, report.Version);
    }

    private async Task ApplyViewAsync(Report report, ReportViewConfig config, CancellationToken cancellationToken)
    {
        if (config.DefaultTab is not ("text" or "table" or "chart"))
        {
            throw new AgentException("Выберите представление отчёта.", StatusCodes.Status400BadRequest);
        }

        try
        {
            await reports.ApplyDraftViewAsync(report, config, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            throw new AgentException(exception.Message, StatusCodes.Status400BadRequest, exception);
        }
    }

    private async Task<DashboardReport> CreateTextReportAsync(
        Guid conversationId, string resultId, string title, CancellationToken cancellationToken)
    {
        // У таблицы из Markdown нет набора данных, поэтому агент не создаёт для неё черновик.
        var answer = await conversations.FindAnswerAsync(conversationId, resultId, cancellationToken)
            ?? throw new AgentException("Исходный ответ не найден.", StatusCodes.Status404NotFound);
        var report = await reports.AddAsync(title, clock.GetUtcNow(), cancellationToken);
        report.ConversationId = conversationId;
        report.ResultId = resultId;
        report.SourceText = answer;
        return new DashboardReport(report.Id, report.Version);
    }
}
