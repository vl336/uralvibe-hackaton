namespace HrAssistant.Features.Reports.Helpers;

internal static class ReportLinks
{
    public static string Workspace(string reportId) => $"/workspace?reportId={Uri.EscapeDataString(reportId)}";

    public static string SharedWorkspace(string reportId, string token) =>
        $"/workspace?reportId={Uri.EscapeDataString(reportId)}&share={Uri.EscapeDataString(token)}";
}
