using HrAssistant.Api.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record DashboardBinding(
    DashboardSource Source,
    CachedDataSet? DataSet = null,
    string? ValueColumn = null);
