using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Services;

internal sealed class AnalyticsAccessProvider : IAnalyticsAccessProvider
{
    public AccountProfile? Profile { get; set; }

    public Task<AnalyticsAccess> GetAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Profile?.Access ?? AnalyticsAccess.Denied);
    }
}
