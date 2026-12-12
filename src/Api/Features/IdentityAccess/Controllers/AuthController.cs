using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.DTOs.Requests;
using HrAssistant.Features.IdentityAccess.DTOs.Responses;
using HrAssistant.Features.IdentityAccess.Helpers;
using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.IdentityAccess.Controllers;

[ApiController]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/auth")]
public sealed class AuthController(
    IMediator mediator,
    IOptions<IdentityConfig> configOptions) : ControllerBase
{
    private const string RefreshCookieName = "__Host-hr_refresh";

    [AllowAnonymous]
    [EnableRateLimiting("identity")]
    [HttpPost("register")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        var command = new RegisterCommand(request.Email ?? "", request.Password ?? "", request.Name ?? "");
        var userId = await mediator.Send(command, cancellationToken);
        if (userId is null)
        {
            return ProblemWithCode(StatusCodes.Status409Conflict,
                "Учётная запись с таким адресом уже существует.",
                "EMAIL_ALREADY_REGISTERED");
        }

        return StatusCode(StatusCodes.Status201Created, new RegisterResponse(userId.Value));
    }

    [AllowAnonymous]
    [EnableRateLimiting("identity")]
    [HttpPost("login")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        var result = await mediator.Send(new LoginCommand(request.Email ?? "", request.Password ?? ""), cancellationToken);
        if (result.Status == LoginStatus.EmailNotConfirmed)
        {
            return ProblemWithCode(StatusCodes.Status403Forbidden,
                "Подтвердите почту, перейдя по ссылке из письма.",
                "EMAIL_NOT_CONFIRMED");
        }

        if (result.Status != LoginStatus.Success || result.Tokens is null)
        {
            return ProblemWithCode(StatusCodes.Status401Unauthorized,
                "Неверный адрес или пароль.",
                "INVALID_CREDENTIALS");
        }

        Response.Cookies.Append(RefreshCookieName, result.Tokens.RefreshToken, RefreshCookieOptions(result.Tokens.RefreshExpiresAt));
        return Ok(new TokenResponse(result.Tokens.AccessToken, result.Tokens.ExpiresIn));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        var tokens = await mediator.Send(new RefreshSessionCommand(Request.Cookies[RefreshCookieName]), cancellationToken);
        if (tokens is null)
        {
            Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
            return ProblemWithCode(StatusCodes.Status401Unauthorized,
                "Сессия истекла или была отозвана.",
                "INVALID_REFRESH_SESSION");
        }

        Response.Cookies.Append(RefreshCookieName, tokens.RefreshToken, RefreshCookieOptions(tokens.RefreshExpiresAt));
        return Ok(new TokenResponse(tokens.AccessToken, tokens.ExpiresIn));
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        await mediator.Send(new LogoutCommand(Request.Cookies[RefreshCookieName]), cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
        return NoContent();
    }

    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        await mediator.Send(new ForgotPasswordCommand(request.Email ?? ""), cancellationToken);
        return Accepted();
    }

    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        var reset = await mediator.Send(
            new ResetPasswordCommand(request.Token ?? "", request.NewPassword ?? ""), cancellationToken);
        if (!reset)
        {
            return ProblemWithCode(StatusCodes.Status400BadRequest,
                "Ссылка для сброса пароля недействительна или устарела.",
                "INVALID_OR_EXPIRED_RESET_TOKEN");
        }

        return NoContent();
    }

    [Authorize]
    [EnableRateLimiting("password-reset")]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var status = await mediator.Send(
            new ChangePasswordCommand(
                userId,
                request.CurrentPassword ?? "",
                request.NewPassword ?? "",
                Request.Cookies[RefreshCookieName]),
            cancellationToken);

        return status switch
        {
            ChangePasswordStatus.Success => NoContent(),
            ChangePasswordStatus.InvalidCurrentPassword => ProblemWithCode(
                StatusCodes.Status400BadRequest,
                "Текущий пароль указан неверно.",
                "INVALID_CURRENT_PASSWORD"),
            _ => Unauthorized()
        };
    }

    [AllowAnonymous]
    [EnableRateLimiting("identity")]
    [HttpPost("confirm-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        var confirmed = await mediator.Send(new ConfirmEmailCommand(request.Token ?? ""), cancellationToken);
        if (!confirmed)
        {
            return ProblemWithCode(StatusCodes.Status400BadRequest,
                "Ссылка для подтверждения почты недействительна или устарела.",
                "INVALID_OR_EXPIRED_CONFIRMATION_TOKEN");
        }

        return NoContent();
    }

    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("resend-confirmation")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendConfirmation(
        [FromBody] ResendConfirmationRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return OriginNotAllowed();
        }

        await mediator.Send(new ResendEmailConfirmationCommand(request.Email ?? ""), cancellationToken);
        return Accepted();
    }

    [Authorize]
    [HttpGet("~/api/users/me")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var currentUser = await mediator.Send(new GetCurrentUserQuery(userId), cancellationToken);
        return ProfileResponse(currentUser);
    }

    [Authorize]
    [HttpPatch("~/api/users/me")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateName(
        [FromBody] UpdateCurrentUserNameRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var currentUser = await mediator.Send(
            new UpdateCurrentUserNameCommand(userId, request.Name?.Trim() ?? ""), cancellationToken);
        return ProfileResponse(currentUser);
    }

    [Authorize]
    [HttpGet("~/api/users/me/access")]
    [ProducesResponseType<CurrentUserAccessResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAccess(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var access = await mediator.Send(new GetCurrentUserAccessQuery(userId), cancellationToken);
        return access is null
            ? Unauthorized()
            : Ok(new CurrentUserAccessResponse(
                AccessResponseMapper.ToResponse(access.Role),
                access.AllOrganizations,
                access.OrganizationScopes.Select(AccessResponseMapper.ToResponse).ToArray()));
    }

    private IActionResult ProfileResponse(AccountProfile? currentUser) => currentUser is null
        ? Unauthorized()
        : Ok(new CurrentUserResponse(
            currentUser.Id, currentUser.Email, currentUser.Name, currentUser.Role,
            currentUser.Permissions, currentUser.Access.AllOrganizations,
            currentUser.Access.Organizations.Select(scope =>
                new OrganizationScopeResponse(scope.OrganizationUnitId, scope.IncludeChildren)).ToArray(),
            currentUser.CanViewUsage));

    private bool HasTrustedOrigin()
    {
        if (!Request.Headers.TryGetValue("Origin", out var originHeader)
            || !Uri.TryCreate(originHeader.ToString(), UriKind.Absolute, out var origin))
        {
            return false;
        }

        var normalizedOrigin = origin.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        return configOptions.Value.AllowedOrigins.Any(allowedOrigin =>
            string.Equals(allowedOrigin.TrimEnd('/'), normalizedOrigin, StringComparison.OrdinalIgnoreCase));
    }

    private ObjectResult OriginNotAllowed() =>
        ProblemWithCode(StatusCodes.Status403Forbidden,
            "Origin этого запроса не разрешён.",
            "ORIGIN_NOT_ALLOWED");

    private ObjectResult ProblemWithCode(int statusCode, string title, string code)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode: statusCode, title: title);
        problem.Extensions["code"] = code;
        return new ObjectResult(problem) { StatusCode = statusCode };
    }

    private static CookieOptions RefreshCookieOptions(DateTimeOffset? expiresAt = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expiresAt,
        IsEssential = true
    };
}
