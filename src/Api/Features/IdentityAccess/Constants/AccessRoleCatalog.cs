using HrAssistant.Data.Entities;

namespace HrAssistant.Features.IdentityAccess.Constants;

internal static class AccessRoleCatalog
{
    internal const string HrRoleCode = "HR";
    internal const string ManagerRoleCode = "MANAGER";
    internal const string AdminRoleCode = UserAccount.AdminRole;
    internal const string MemberRoleCode = UserAccount.UserRole;

    internal const string ManageRoles = "access.roles.manage";
    internal const string ExecuteAnalytics = "analytics.execute";
    internal const string ShareReports = "reports.share";

    internal static readonly string[] RoleCodes =
    [
        AdminRoleCode,
        HrRoleCode,
        ManagerRoleCode,
        MemberRoleCode
    ];

    internal static readonly string[] PermissionCodes = [ManageRoles, ExecuteAnalytics, ShareReports];
}
