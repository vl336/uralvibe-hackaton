using HrAssistant.Data.Entities;

namespace HrAssistant.Features.Reports.Models;

internal sealed record ReportCatalogEntry(
    Report Report,
    string Scope,
    bool HasChart,
    int? LatestRowCount,
    bool IsFavorite);
