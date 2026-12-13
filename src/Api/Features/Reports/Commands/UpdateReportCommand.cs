using System.Text.Json;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Queries;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record UpdateReportCommand(
    string ReportId,
    UpdateReportRequest Request) : IRequest<ReportResponse>;

internal sealed class UpdateReportHandler(
    ReportRepository reports,
    IReportAccessPolicy accessPolicy,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateReportCommand, ReportResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> AllowedViewModes = new(StringComparer.Ordinal) { "text", "table", "chart" };

    public async Task<ReportResponse> Handle(UpdateReportCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        var evaluation = await accessPolicy.EnsureCanEditAsync(report, cancellationToken);

        if (command.Request.Version is { } expectedVersion && expectedVersion != report.Version)
        {
            throw new ReportConcurrencyException(report.Id);
        }

        string? validatedTitle = null;
        if (command.Request.Title is { } newTitle)
        {
            var trimmed = newTitle.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                throw new ArgumentException("Название отчёта не может быть пустым.", nameof(command));
            }

            validatedTitle = trimmed;
        }

        string? validatedViewMode = null;
        if (command.Request.ViewMode is { } newViewMode)
        {
            if (!AllowedViewModes.Contains(newViewMode))
            {
                throw new ArgumentException($"Недопустимый режим отображения '{newViewMode}'.", nameof(command));
            }

            validatedViewMode = newViewMode;
        }

        var viewConfigJson = command.Request.ViewConfig is { } newViewConfig
            ? JsonSerializer.Serialize(newViewConfig, JsonOptions)
            : null;

        await reports.ApplyResultAndSaveAsync(
            report,
            command.Request.ResultId,
            validatedTitle,
            validatedViewMode,
            viewConfigJson,
            timeProvider.GetUtcNow(),
            cancellationToken);
        return GetReportHandler.MapReport(report, evaluation.Capabilities);
    }
}
