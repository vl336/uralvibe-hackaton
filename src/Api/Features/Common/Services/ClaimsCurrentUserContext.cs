using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Entities;

namespace HrAssistant.Api.Features.Common.Services;

internal sealed class ClaimsCurrentUserContext(IHttpContextAccessor httpContextAccessor) : ICurrentUserContext
{
    public string UserId
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            if (principal?.Identity is not { IsAuthenticated: true })
            {
                throw new UnauthorizedAccessException("Пользователь не аутентифицирован.");
            }

            var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(sub))
            {
                throw new UnauthorizedAccessException("В токене отсутствует идентификатор пользователя.");
            }

            return sub;
        }
    }

    public string Role =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role)
        ?? string.Empty;

    public bool CanViewSql
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            if (principal?.Identity is not { IsAuthenticated: true })
            {
                return false;
            }

            if (principal.FindFirstValue("sql:read") is { } sqlClaim
                && bool.TryParse(sqlClaim, out var allowed))
            {
                return allowed;
            }

            return principal.IsInRole(UserAccount.UserRole) || principal.IsInRole(UserAccount.AdminRole);
        }
    }
}
