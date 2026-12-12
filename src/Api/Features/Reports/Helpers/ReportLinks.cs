namespace HrAssistant.Features.Reports.Helpers;

internal static class ReportLinks
{
    public static string Workspace(string reportId) => $"/workspace?reportId={Uri.EscapeDataString(reportId)}";
}
