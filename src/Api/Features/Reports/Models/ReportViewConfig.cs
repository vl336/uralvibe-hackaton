using System.Text.Json;

namespace HrAssistant.Features.Reports.Models;

public sealed record ReportViewConfig(
    string DataSetId,
    string DefaultTab,
    IReadOnlyList<string> VisibleColumns,
    IReadOnlyList<ReportFilterRule> Filters,
    IReadOnlyList<ReportSortRule> Sorting);

public sealed record ReportFilterRule(
    string Column,
    string Operator,
    JsonElement? Value);

public sealed record ReportSortRule(
    string Column,
    string Direction);

public sealed record ReportDataScope(
    string SourceId,
    string Classification = "synthetic",
    IReadOnlyList<string>? AllowedRoles = null);
