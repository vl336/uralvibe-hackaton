using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HrAssistant.Api.Features.Common.Services;

// До подключения авторизации в локальной песочнице один владелец всех синтетических данных.
internal sealed class LocalWorkspace(IHostEnvironment environment, IConfiguration configuration) : IAuthorizationFilter
{
    public const string OwnerId = "local-synthetic";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var address = context.HttpContext.Connection.RemoteIpAddress;
        if (!environment.IsDevelopment() || address is null || !IPAddress.IsLoopback(address))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
        }
        else if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Application")))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Не настроена база приложения. Задайте ConnectionStrings__Application."
            }) { StatusCode = StatusCodes.Status503ServiceUnavailable };
        }
    }
}
