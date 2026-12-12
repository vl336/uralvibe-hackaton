namespace HrAssistant.Features.IdentityAccess.DTOs.Requests;

public sealed record RegisterRequest(string? Email, string? Password, string? Name);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record ForgotPasswordRequest(string? Email);

public sealed record ResetPasswordRequest(string? Token, string? NewPassword);

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

public sealed record ConfirmEmailRequest(string? Token);

public sealed record ResendConfirmationRequest(string? Email);
