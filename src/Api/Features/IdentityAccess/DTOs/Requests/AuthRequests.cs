namespace HrAssistant.Features.IdentityAccess.DTOs.Requests;

public sealed record RegisterRequest(string? Email, string? Password, string? Name);

public sealed record LoginRequest(string? Email, string? Password);
