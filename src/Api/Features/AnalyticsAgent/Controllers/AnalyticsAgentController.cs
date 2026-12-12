using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Features.AnalyticsAgent.Commands;
using HrAssistant.Features.AnalyticsAgent.DTOs.Requests;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.AnalyticsAgent.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ServiceFilter<LocalWorkspace>]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/analytics-agent")]
public sealed class AnalyticsAgentController(ISender sender) : ControllerBase
{
    [HttpPost("chat")]
    [ProducesResponseType(typeof(void), StatusCodes.Status200OK, "text/event-stream")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IResult> Stream([FromBody] StreamAnalyticsRequest request, CancellationToken cancellationToken)
    {
        var command = new StreamAnalyticsCommand(request.Question.Trim(), request.ConversationId);
        var updates = await sender.Send(command, cancellationToken);
        return updates is null ? TypedResults.NotFound() : TypedResults.ServerSentEvents(updates);
    }
}
