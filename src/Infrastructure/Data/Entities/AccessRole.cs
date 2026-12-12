namespace HrAssistant.Data.Entities;

public sealed class AccessRole
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string[] Permissions { get; set; } = [];
    public string DataGrants { get; set; } = "[]";
}
