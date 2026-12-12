namespace HrAssistant.Data.Entities;

public sealed class UserRoleAssignment
{
    public Guid UserId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public bool AllOrganizations { get; set; }
    public string OrganizationScopes { get; set; } = "[]";
}
