using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class DashboardSourceReader(ConversationRepository conversations, IAnalyticsQueryRunner runner)
    : IDashboardSourceReader
{
    public async Task<IReadOnlyList<DashboardSource>> GetLibraryAsync(
        Guid conversationId, CancellationToken cancellationToken)
    {
        var entries = await conversations.GetDashboardEntriesAsync(conversationId, null, includeDeleted: false, cancellationToken);
        return entries.SelectMany(DashboardSourceMapper.Bind).Select(binding => binding.Source).ToArray();
    }

    public async Task<IReadOnlyList<DashboardSource>> GetSelectedAsync(
        Guid conversationId, IReadOnlyCollection<string> sourceIds, CancellationToken cancellationToken)
    {
        var bindings = await FindAsync(conversationId, sourceIds, includeDeleted: false, cancellationToken);
        return bindings.Select(binding => binding.Source).ToArray();
    }

    public async Task<IReadOnlyList<DashboardSource>> RefreshAsync(
        Guid conversationId, IReadOnlyCollection<string> sourceIds, CancellationToken cancellationToken)
    {
        var bindings = await FindAsync(conversationId, sourceIds, includeDeleted: true, cancellationToken);
        var refreshed = new Dictionary<(string ResultId, string DataSetId), QueryDataSet>();
        var sources = new List<DashboardSource>(bindings.Length);
        foreach (var binding in bindings)
        {
            if (binding.DataSet is not { } original)
            {
                sources.Add(binding.Source);
                continue;
            }

            var key = (binding.Source.ResultId, original.DataSetId);
            if (!refreshed.TryGetValue(key, out var data))
            {
                data = await runner.ExecuteAsync(original.SourceId, original.RefreshPlan ?? original.Sql, cancellationToken);
                refreshed.Add(key, data);
            }

            sources.Add(DashboardSourceMapper.Refresh(binding, data));
        }

        return sources;
    }

    private async Task<DashboardBinding[]> FindAsync(
        Guid conversationId, IReadOnlyCollection<string> sourceIds, bool includeDeleted, CancellationToken cancellationToken)
    {
        var selected = sourceIds.ToHashSet(StringComparer.Ordinal);
        var resultIds = selected.Select(id => id.Split(':', 2)[0]).Distinct().ToArray();
        var entries = await conversations.GetDashboardEntriesAsync(conversationId, resultIds, includeDeleted, cancellationToken);
        var bindings = entries.SelectMany(DashboardSourceMapper.Bind)
            .Where(binding => selected.Contains(binding.Source.Id)).ToArray();
        if (bindings.Length != selected.Count)
        {
            throw new AgentException("Один из выбранных блоков недоступен в этом диалоге.", 400);
        }

        return bindings;
    }
}
