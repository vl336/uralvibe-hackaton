using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Helpers;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record ListReportsQuery(ListReportsRequest Filters) : IRequest<ReportListResponse>;

internal sealed class ListReportsHandler(
    ReportCatalogRepository reports,
    IReportAccessPolicy accessPolicy,
    TimeProvider timeProvider) : IRequestHandler<ListReportsQuery, ReportListResponse>
{
    public async Task<ReportListResponse> Handle(ListReportsQuery query, CancellationToken cancellationToken)
    {
        var filters = query.Filters;
        var candidates = await reports.ListAsync(filters.Scope == "shared", cancellationToken);
        var authors = await reports.GetAuthorsAsync(candidates.Select(item => item.Report.OwnerId), cancellationToken);
        var visible = new List<ReportSummaryResponse>();

        foreach (var item in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var access = await accessPolicy.EvaluateAsync(item.Report, cancellationToken);
            if (!access.CanRead)
            {
                continue;
            }

            var author = authors.GetValueOrDefault(item.Report.OwnerId, "Автор недоступен");
            visible.Add(ReportCatalog.Summarize(item, filters.Scope, author, access.Capabilities));
        }

        return ReportCatalog.Page(visible, filters, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
    }
}
