using HrAssistant.Features.Conversations.DTOs.Responses;
using HrAssistant.Features.Conversations.Exceptions;
using HrAssistant.Features.Conversations.Queries;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.Conversations.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[Route("api/conversations")]
public sealed class ConversationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ConversationSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConversationSummaryDto>>> List(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetConversationsQuery(), cancellationToken));

    [HttpGet("{conversationId}")]
    [ProducesResponseType<ConversationDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationDetailDto>> GetById(
        string conversationId,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await sender.Send(new GetConversationByIdQuery(conversationId), cancellationToken);
            return Ok(result);
        }
        catch (ConversationNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Диалог не найден", Detail = ex.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (ConversationAccessDeniedException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Title = "Доступ запрещён", Detail = ex.Message, Status = StatusCodes.Status403Forbidden });
        }
    }
}
