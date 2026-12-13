using HrAssistant.Api.Features.Common.Contracts;
using MediatR;

namespace HrAssistant.Features.Dashboards.Queries;

internal sealed record GetDashboardLibraryQuery(Guid ConversationId) : IRequest<IReadOnlyList<DashboardSource>>;

internal sealed class GetDashboardLibraryHandler(IDashboardSourceReader reader)
    : IRequestHandler<GetDashboardLibraryQuery, IReadOnlyList<DashboardSource>>
{
    public Task<IReadOnlyList<DashboardSource>> Handle(
        GetDashboardLibraryQuery query, CancellationToken cancellationToken) =>
        reader.GetLibraryAsync(query.ConversationId, cancellationToken);
}
