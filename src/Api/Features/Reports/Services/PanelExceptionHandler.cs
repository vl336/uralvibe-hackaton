using HrAssistant.Features.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace HrAssistant.Features.Reports.Services;

internal sealed class PanelExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not AgentException error)
        {
            return false;
        }

        await Results.Problem(statusCode: error.StatusCode, detail: error.Message).ExecuteAsync(context);
        return true;
    }
}
