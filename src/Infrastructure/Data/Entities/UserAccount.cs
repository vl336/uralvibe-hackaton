namespace HrAssistant.Data.Entities;

public sealed class UserAccount
{
    public const string UserRole = "user";
    public const string AdminRole = "admin";

    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = UserRole;
    public string Status { get; set; } = "active";
    public DateTimeOffset CreatedAt { get; set; }
}
