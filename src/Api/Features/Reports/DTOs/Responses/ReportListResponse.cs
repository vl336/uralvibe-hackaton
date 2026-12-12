namespace HrAssistant.Features.Reports.DTOs.Responses;

public sealed record ReportListResponse(
    IReadOnlyList<ReportSummaryResponse> Items,
    int Total,
    int Offset,
    int Limit,
    IReadOnlyList<string> Authors);

public sealed record ReportSummaryResponse(
    string Id,
    string Scope,
    string Title,
    string Author,
    DateOnly Updated,
    DateTimeOffset UpdatedAt,
    string Type,
    string View,
    int Rows,
    bool IsFavorite,
    string ShareUrl,
    ReportCapabilitiesDto Capabilities);
