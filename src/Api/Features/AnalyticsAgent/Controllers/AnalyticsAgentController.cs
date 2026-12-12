using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Features.AnalyticsAgent.DTOs.Requests;
using HrAssistant.Features.AnalyticsAgent.Queries;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Conversations.Contracts;
using HrAssistant.Features.Conversations.Exceptions;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.AnalyticsAgent.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[Route("api/analytics-agent")]
public sealed class AnalyticsAgentController(
    ISender sender,
    IConversationService conversationService,
    ICurrentUserContext currentUser) : ControllerBase
{
    [HttpPost("chat")]
    [ProducesResponseType(typeof(void), StatusCodes.Status200OK, "text/event-stream")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IResult> Stream([FromBody] StreamAnalyticsRequest request, CancellationToken cancellationToken)
    {
        var ownerId = currentUser.UserId;
        StartedConversationRun startedRun;
        try
        {
            startedRun = await conversationService.StartRunAsync(
                request.ConversationId,
                request.Question,
                ownerId,
                cancellationToken);
        }
        catch (ConversationNotFoundException ex)
        {
            return TypedResults.NotFound(new ProblemDetails
            {
                Title = "Диалог не найден",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (ConversationAccessDeniedException ex)
        {
            return TypedResults.Problem(
                title: "Доступ запрещён",
                detail: ex.Message,
                statusCode: StatusCodes.Status403Forbidden);
        }

        IReadOnlyList<ConversationTurn> history = request.ConversationId is null && request.History is { Count: > 0 }
            ? request.History.Select(turn => new ConversationTurn(turn.Question, turn.Answer)).ToArray()
            : startedRun.History;

        var updates = sender.CreateStream(
            new StreamAnalyticsQuery(startedRun.ConversationId, startedRun.RunId, ownerId, request.Question, history),
            cancellationToken);
        return TypedResults.ServerSentEvents(updates);
    }
}
