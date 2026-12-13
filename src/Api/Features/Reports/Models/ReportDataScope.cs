namespace HrAssistant.Features.Reports.Models;

public sealed record ReportDataScope(
    string SourceId,
    string Classification = "synthetic",
    IReadOnlyList<string>? AllowedRoles = null);
