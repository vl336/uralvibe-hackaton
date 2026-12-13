namespace HrAssistant.Api.Features.Common.Contracts;

public interface IDashboardSourceReader
{
    Task<IReadOnlyList<DashboardSource>> GetLibraryAsync(Guid conversationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DashboardSource>> GetSelectedAsync(
        Guid conversationId, IReadOnlyCollection<string> sourceIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<DashboardSource>> RefreshAsync(
        Guid conversationId, IReadOnlyCollection<string> sourceIds, CancellationToken cancellationToken);
}
