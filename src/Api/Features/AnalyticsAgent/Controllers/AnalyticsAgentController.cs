using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Features.AnalyticsAgent.DTOs.Requests;
using HrAssistant.Features.AnalyticsAgent.Queries;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.AnalyticsAgent.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ServiceFilter<LocalWorkspace>]
[Route("api/analytics-agent")]
public sealed class AnalyticsAgentController(ISender sender) : ControllerBase
{
    [HttpPost("chat")]
    [ProducesResponseType(typeof(void), StatusCodes.Status200OK, "text/event-stream")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public IResult Stream([FromBody] StreamAnalyticsRequest request, CancellationToken cancellationToken)
    {
        var history = request.History?.Select(turn => new ConversationTurn(turn.Question, turn.Answer)).ToArray() ?? [];
        var updates = sender.CreateStream(new StreamAnalyticsQuery(request.Question, history), cancellationToken);
        return TypedResults.ServerSentEvents(updates);
    }
}
