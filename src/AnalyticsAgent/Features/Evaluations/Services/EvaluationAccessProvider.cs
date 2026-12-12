using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Evaluations.Services;

internal sealed class EvaluationAccessProvider : IAnalyticsAccessProvider
{
    public Task<AnalyticsAccess> GetAsync(CancellationToken cancellationToken) =>
        Task.FromResult(AnalyticsAccess.Company);
}
