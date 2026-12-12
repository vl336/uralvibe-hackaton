using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Queries;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record UpdateReportCommand(
    string ReportId,
    UpdateReportRequest Request) : IRequest<ReportResponse>;

internal sealed class UpdateReportHandler(
    ReportRepository reports,
    HrAssistantDbContext dbContext,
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

        if (command.Request.Title is { } newTitle)
        {
            var trimmed = newTitle.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                throw new ArgumentException("Название отчёта не может быть пустым.", nameof(command));
            }

            report.Title = trimmed;
        }

        if (command.Request.ViewMode is { } newViewMode)
        {
            if (!AllowedViewModes.Contains(newViewMode))
            {
                throw new ArgumentException($"Недопустимый режим отображения '{newViewMode}'.", nameof(command));
            }

            report.ViewMode = newViewMode;
        }

        if (command.Request.ViewConfig is { } newViewConfig)
        {
            report.ViewConfig = JsonSerializer.Serialize(newViewConfig, JsonOptions);
        }

        report.Status = "saved";
        report.Version += 1;
        report.UpdatedAt = timeProvider.GetUtcNow();

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReportConcurrencyException(report.Id);
        }

        return GetReportHandler.MapReport(report, evaluation.Capabilities);
    }
}
