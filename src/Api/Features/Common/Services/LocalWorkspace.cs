using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HrAssistant.Api.Features.Common.Services;

internal sealed class LocalWorkspace(IHostEnvironment environment, IConfiguration configuration) : IAuthorizationFilter
{
    public const string LegacyOwnerId = "local-synthetic";

    private Guid? userId;

    public Guid UserId => userId ?? throw new InvalidOperationException("Не определён владелец рабочего пространства.");
    public string OwnerId => UserId.ToString();

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var address = context.HttpContext.Connection.RemoteIpAddress;
        if (!environment.IsDevelopment() || address is null || !IPAddress.IsLoopback(address))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
        }
        else if (!Guid.TryParse(context.HttpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
        {
            context.Result = new UnauthorizedResult();
        }
        else if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Application")))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Не настроена база приложения. Задайте ConnectionStrings__Application."
            }) { StatusCode = StatusCodes.Status503ServiceUnavailable };
        }
        else
        {
            userId = id;
        }
    }
}
