using System.Text.Json;
using System.Text.Json.Serialization;

namespace HrAssistant.Features.Reports.Contracts;

public sealed record ReportViewConfig(
    string DataSetId,
    string DefaultTab,
    IReadOnlyList<string> VisibleColumns,
    IReadOnlyList<ReportFilterRule> Filters,
    IReadOnlyList<ReportSortRule> Sorting,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? ChartOrder = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? FullWidthChartIds = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string>? ChartViews = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? CombinedTable = null);

public sealed record ReportFilterRule(
    string Column,
    string Operator,
    JsonElement? Value);

public sealed record ReportSortRule(
    string Column,
    string Direction);
