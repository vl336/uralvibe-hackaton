using HrAssistant.Data.Entities;

namespace HrAssistant.Features.IdentityAccess.Constants;

internal static class AccessRoleCatalog
{
    private const string HrRoleCode = "HR";
    private const string ManagerRoleCode = "MANAGER";
    internal const string AdminRoleCode = UserAccount.AdminRole;
    internal const string MemberRoleCode = UserAccount.UserRole;

    internal static readonly string[] RoleCodes =
    [
        AdminRoleCode,
        HrRoleCode,
        ManagerRoleCode,
        MemberRoleCode
    ];

    internal static readonly string[] PermissionCodes =
    [
        "access.roles.manage",
        "analytics.execute",
        "reports.share"
    ];
}
