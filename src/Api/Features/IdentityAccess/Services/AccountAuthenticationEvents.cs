using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.Exceptions;
using HrAssistant.Features.IdentityAccess.Queries;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace HrAssistant.Features.IdentityAccess.Services;

internal sealed class AccountAuthenticationEvents(
    ISender sender, AnalyticsAccessProvider access, IConfiguration configuration) : JwtBearerEvents
{
    public override Task MessageReceived(MessageReceivedContext context)
    {
        var accessToken = context.Request.Query["access_token"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(accessToken)
            && context.HttpContext.Request.Path.StartsWithSegments("/api/speech/stream"))
        {
            context.Token = accessToken;
        }

        return Task.CompletedTask;
    }

    public override async Task TokenValidated(TokenValidatedContext context)
    {
        if (!Guid.TryParse(context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            || userId == Guid.Empty)
        {
            context.Fail("Не удалось определить учётную запись.");
            return;
        }

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Application")))
        {
            context.Fail(new ApplicationDatabaseNotConfiguredException());
            return;
        }

        var profile = await sender.Send(new GetCurrentUserQuery(userId), context.HttpContext.RequestAborted);
        if (profile is null || !AccessRoleCatalog.RoleCodes.Contains(profile.Role, StringComparer.Ordinal))
        {
            context.Fail("Учётная запись недоступна.");
            return;
        }

        access.Profile = profile;
        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(ClaimTypes.Role, profile.Role),
                new Claim(IdentityPolicies.ViewUsage, profile.CanViewUsage.ToString()),
                .. profile.Permissions.Select(permission => new Claim(IdentityPolicies.PermissionClaim, permission))
            ],
            JwtBearerDefaults.AuthenticationScheme,
            JwtRegisteredClaimNames.Sub,
            ClaimTypes.Role));
    }

    public override Task Challenge(JwtBearerChallengeContext context)
    {
        if (context.AuthenticateFailure is not ApplicationDatabaseNotConfiguredException error)
        {
            return base.Challenge(context);
        }

        context.HandleResponse();
        return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: error.Message)
            .ExecuteAsync(context.HttpContext);
    }

    public override Task Forbidden(ForbiddenContext context)
    {
        var metadata = context.HttpContext.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>();
        if (metadata?.Any(item => item.Policy == IdentityPolicies.Analytics) != true)
        {
            return base.Forbidden(context);
        }

        return Results.Problem(
            statusCode: StatusCodes.Status403Forbidden,
            title: "Доступ к аналитике закрыт. Попросите администратора проверить роль, разрешения и подразделения.")
            .ExecuteAsync(context.HttpContext);
    }
}
