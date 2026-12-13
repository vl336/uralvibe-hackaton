using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Helpers;
using HrAssistant.Features.Reports.Models;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record GetReportQuery(string ReportId, string? ShareToken = null) : IRequest<ReportResponse?>;

internal sealed class GetReportHandler(
    ReportRepository reports,
    ICurrentUserContext currentUser,
    IConversationAccess conversations,
    ReportShareLinkService shareLinks) : IRequestHandler<GetReportQuery, ReportResponse?>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ReportResponse?> Handle(GetReportQuery request, CancellationToken cancellationToken)
    {
        var report = await reports.FindAsync(request.ReportId, cancellationToken);
        if (report is null)
        {
            return null;
        }

        var evaluation = await shareLinks.EvaluateWithShareTokenAsync(report, request.ShareToken, cancellationToken);
        if (!evaluation.CanRead)
        {
            throw new ReportAccessDeniedException(report.Id);
        }

        var canOpenConversation = report.OwnerId == currentUser.UserId
            && report.ConversationId is { } id
            && await conversations.CanReadAsync(id, cancellationToken);
        return MapReport(report, evaluation.Capabilities, canOpenConversation ? report.ConversationId : null);
    }

    internal static ReportResponse MapReport(
        Report report, ReportCapabilitiesDto capabilities, Guid? conversationId = null)
    {
        var chartSpec = !string.IsNullOrWhiteSpace(report.ChartSpec)
            ? JsonSerializer.Deserialize<ChartSpec>(report.ChartSpec, JsonOptions)
            : null;

        var viewConfig = !string.IsNullOrWhiteSpace(report.ViewConfig) && report.ViewConfig != "{}"
            ? JsonSerializer.Deserialize<ReportViewConfig>(report.ViewConfig, JsonOptions)
            : null;

        var latestSnapshot = report.Snapshots
            .OrderByDescending(s => s.SnapshotNo)
            .FirstOrDefault();

        var snapshotDto = latestSnapshot is not null
            ? ReportSnapshotMapper.ToDto(latestSnapshot, capabilities.CanViewSql)
            : null;

        return new ReportResponse(
            report.Id,
            report.Title,
            report.ReportPanels.Select(PanelMapper.ToResponse).ToArray(),
            report.Status,
            report.SuggestedTitle,
            report.SourceText,
            viewConfig?.DefaultTab ?? report.ViewMode,
            report.ViewMode,
            chartSpec,
            viewConfig,
            snapshotDto,
            capabilities.CanViewSql ? latestSnapshot?.Sql : null,
            capabilities with { CanRefresh = capabilities.CanRefresh && latestSnapshot is not null },
            ReportLinks.Workspace(report.Id),
            report.Version,
            report.CreatedAt,
            report.UpdatedAt,
            report.Favorites.Count > 0,
            conversationId);
    }
}
