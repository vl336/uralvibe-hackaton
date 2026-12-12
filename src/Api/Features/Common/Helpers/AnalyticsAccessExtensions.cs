using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Api.Features.Common.Helpers;

internal static class AnalyticsAccessExtensions
{
    public static async Task<string> RequireScopeKeyAsync(
        this IAnalyticsAccessProvider provider, CancellationToken cancellationToken)
    {
        var access = await provider.GetAsync(cancellationToken);
        return access.IsAllowed
            ? access.ScopeKey
            : throw new AgentException("Нет доступа к данным аналитики.", StatusCodes.Status403Forbidden);
    }
}
