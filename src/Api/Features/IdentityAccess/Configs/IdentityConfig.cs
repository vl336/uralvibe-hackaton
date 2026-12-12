namespace HrAssistant.Features.IdentityAccess.Configs;

public sealed class IdentityConfig
{
    public string Issuer { get; set; } = "HrAssistant.Api";
    public string Audience { get; set; } = "HrAssistant.Web";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public int PasswordResetTokenMinutes { get; set; } = 30;
    public int PasswordResetCooldownSeconds { get; set; } = 60;
    public int EmailConfirmationTokenHours { get; set; } = 24;
    public int EmailConfirmationCooldownSeconds { get; set; } = 60;
    public string[] AllowedOrigins { get; set; } = [];

    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(Issuer)
        && !string.IsNullOrWhiteSpace(Audience)
        && !string.IsNullOrWhiteSpace(SigningKey)
        && System.Text.Encoding.UTF8.GetByteCount(SigningKey) >= 32
        && AccessTokenMinutes is >= 1 and <= 60
        && RefreshTokenDays is >= 1 and <= 30
        && PasswordResetTokenMinutes is >= 5 and <= 120
        && PasswordResetCooldownSeconds is >= 0 and <= 600
        && EmailConfirmationTokenHours is >= 1 and <= 168
        && EmailConfirmationCooldownSeconds is >= 0 and <= 600
        && AllowedOrigins.Length > 0
        && AllowedOrigins.All(IsHttpsOrigin);

    private static bool IsHttpsOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.UserInfo.Length == 0
        && uri.AbsolutePath == "/"
        && string.IsNullOrEmpty(uri.Query)
        && string.IsNullOrEmpty(uri.Fragment);
}
