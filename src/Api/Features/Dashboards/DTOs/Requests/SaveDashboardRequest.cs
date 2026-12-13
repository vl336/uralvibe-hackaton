using HrAssistant.Features.Dashboards.Models;
using HrAssistant.Features.Reports.Contracts;

namespace HrAssistant.Features.Dashboards.DTOs.Requests;

public sealed record SaveDashboardRequest(
    string Title,
    Guid ConversationId,
    IReadOnlyList<DashboardWidget> Widgets,
    long? Version = null,
    string? ReportId = null,
    long? ReportVersion = null,
    ReportViewConfig? ReportViewConfig = null);
