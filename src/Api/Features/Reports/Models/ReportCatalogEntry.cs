using HrAssistant.Data.Entities;

namespace HrAssistant.Features.Reports.Models;

internal sealed record ReportCatalogEntry(
    Report Report,
    bool HasChart,
    int? LatestRowCount,
    bool IsFavorite);
