using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Dashboards.Models;

namespace HrAssistant.Features.Dashboards.DTOs.Responses;

public sealed record DashboardResponse(
    string Id,
    Guid ConversationId,
    string Title,
    DateTimeOffset UpdatedAt,
    long Version,
    IReadOnlyList<DashboardWidget> Widgets,
    IReadOnlyList<DashboardSource> Sources,
    bool CanEdit,
    bool CanShare,
    string? ShareToken,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReportId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? ReportVersion = null);

public sealed record DashboardSummary(
    string Id,
    Guid ConversationId,
    string Title,
    DateTimeOffset UpdatedAt,
    long Version,
    int WidgetCount);

public sealed record DashboardShareResponse(string Token);
