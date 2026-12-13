using System.ComponentModel.DataAnnotations;
using HrAssistant.Features.Reports.Contracts;

namespace HrAssistant.Features.Reports.DTOs.Requests;

public sealed record UpdateReportRequest(
    string? Title = null,
    string? ViewMode = null,
    ReportViewConfig? ViewConfig = null,
    long? Version = null,
    string? ResultId = null);

public sealed record GrantReportAccessRequest(
    [Required(ErrorMessage = "Укажите идентификатор пользователя.")] string UserId,
    string Permission = "viewer");
