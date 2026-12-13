namespace HrAssistant.Features.Reports.Contracts;

internal interface IDashboardReportWriter
{
    // Изменения отчёта и дашборда фиксируются вместе при сохранении дашборда.
    Task<DashboardReport> PrepareAsync(
        Guid conversationId,
        string[] resultIds,
        string fallbackTitle,
        string? reportId,
        long? reportVersion,
        ReportViewConfig? viewConfig,
        CancellationToken cancellationToken);
}

internal sealed record DashboardReport(string Id, long Version);
