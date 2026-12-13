using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Helpers;
using HrAssistant.Features.Dashboards.Repositories;
using MediatR;

namespace HrAssistant.Features.Dashboards.Queries;

internal sealed record GetDashboardQuery(string Id, string? ShareToken) : IRequest<DashboardResponse>;

internal sealed class GetDashboardHandler(DashboardRepository repository)
    : IRequestHandler<GetDashboardQuery, DashboardResponse>
{
    public async Task<DashboardResponse> Handle(GetDashboardQuery query, CancellationToken cancellationToken)
    {
        var entry = await repository.GetAsync(query.Id, cancellationToken, query.ShareToken);
        return entry.ToResponse();
    }
}
