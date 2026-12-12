namespace HrAssistant.Data.Entities;

public sealed class UserRoleScope
{
    public Guid UserId { get; set; }
    public bool AllOrganizations { get; set; }
    public string OrganizationScopes { get; set; } = "[]";
}
