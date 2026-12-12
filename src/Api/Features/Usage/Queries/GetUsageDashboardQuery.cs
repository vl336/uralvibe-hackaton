using HrAssistant.Features.Usage.DTOs.Responses;
using HrAssistant.Features.Usage.Helpers;
using HrAssistant.Features.Usage.Repositories;
using MediatR;

namespace HrAssistant.Features.Usage.Queries;

internal sealed record GetUsageDashboardQuery(int Days) : IRequest<UsageDashboardResponse>;

internal sealed class GetUsageDashboardHandler(UsageRepository usage, TimeProvider clock)
    : IRequestHandler<GetUsageDashboardQuery, UsageDashboardResponse>
{
    public async Task<UsageDashboardResponse> Handle(
        GetUsageDashboardQuery query, CancellationToken cancellationToken)
    {
        var to = clock.GetUtcNow();
        var from = to.AddDays(-query.Days);
        var samples = await usage.ListAsync(from, to, cancellationToken);
        return UsageSummary.Build(samples, query.Days, from, to);
    }
}
