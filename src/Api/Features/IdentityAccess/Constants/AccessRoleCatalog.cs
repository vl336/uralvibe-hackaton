namespace HrAssistant.Features.IdentityAccess.Constants;

internal static class AccessRoleCatalog
{
    internal static readonly string[] RoleCodes = ["HR_ANALYST", "MANAGER", "RECRUITER"];

    internal static readonly string[] PermissionCodes =
    [
        "analytics.execute",
        "reports.share"
    ];
}
