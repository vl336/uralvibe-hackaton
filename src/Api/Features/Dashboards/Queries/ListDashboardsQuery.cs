using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Repositories;
using MediatR;

namespace HrAssistant.Features.Dashboards.Queries;

internal sealed record ListDashboardsQuery(Guid? ConversationId) : IRequest<IReadOnlyList<DashboardSummary>>;

internal sealed class ListDashboardsHandler(DashboardRepository repository)
    : IRequestHandler<ListDashboardsQuery, IReadOnlyList<DashboardSummary>>
{
    public Task<IReadOnlyList<DashboardSummary>> Handle(
        ListDashboardsQuery query, CancellationToken cancellationToken) =>
        repository.ListAsync(query.ConversationId, cancellationToken);
}
