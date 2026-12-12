using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace HrAssistant.Features.Common.Errors;

internal sealed class ApiErrorHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validation)
        {
            return false;
        }

        var errors = validation.Errors
            .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());
        await Results.ValidationProblem(errors, title: validation.Message).ExecuteAsync(context);
        return true;
    }

    public static void CustomizeProblemDetails(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
        var code = problem.Status switch
        {
            StatusCodes.Status400BadRequest => "VALIDATION_FAILED",
            StatusCodes.Status401Unauthorized => "UNAUTHENTICATED",
            StatusCodes.Status403Forbidden => "ACCESS_DENIED",
            StatusCodes.Status429TooManyRequests => "AUTH_RATE_LIMITED",
            _ => null
        };
        if (code is not null)
        {
            problem.Extensions.TryAdd("code", code);
        }
    }
}
