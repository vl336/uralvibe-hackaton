using HrAssistant.Features.Dashboards.Models;

namespace HrAssistant.Features.Dashboards.DTOs.Requests;

public sealed record SaveDashboardRequest(
    string Title,
    Guid ConversationId,
    IReadOnlyList<DashboardWidget> Widgets,
    long? Version = null);
