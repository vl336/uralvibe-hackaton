using System.ComponentModel.DataAnnotations;
using HrAssistant.Features.AnalyticsAgent.Commands;
using HrAssistant.Features.AnalyticsAgent.DTOs.Requests;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Queries;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.AnalyticsAgent.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/analytics-agent")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class AnalyticsAgentController(ISender sender) : ControllerBase
{
    [HttpGet("headcount")]
    [ProducesResponseType<HeadcountDashboardResponse>(StatusCodes.Status200OK)]
    public Task<HeadcountDashboardResponse> Headcount(CancellationToken cancellationToken) =>
        sender.Send(new GetHeadcountDashboardQuery(), cancellationToken);

    [HttpPost("chat")]
    [ProducesResponseType(typeof(void), StatusCodes.Status200OK, "text/event-stream")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IResult> Stream([FromBody] StreamAnalyticsRequest request, CancellationToken cancellationToken)
    {
        var command = new StreamAnalyticsCommand(request.Question.Trim(), request.ConversationId);
        var updates = await sender.Send(command, cancellationToken);
        return updates is null ? TypedResults.NotFound() : TypedResults.ServerSentEvents(updates);
    }

    [HttpGet("conversations")]
    [ProducesResponseType<List<ConversationSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ConversationSummaryResponse>>> List(
        CancellationToken cancellationToken,
        [FromQuery, Range(0, int.MaxValue)] int offset = 0,
        [FromQuery, Range(1, 100)] int limit = 50,
        [FromQuery] bool archived = false,
        [FromQuery, StringLength(200)] string? search = null) =>
        Ok(await sender.Send(new ListConversationsQuery(offset, limit, archived, search), cancellationToken));

    [HttpGet("conversations/{conversationId:guid}")]
    [ProducesResponseType<ConversationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationResponse>> Get(
        Guid conversationId, CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int? beforePosition = null,
        [FromQuery, Range(1, 100)] int limit = 50)
    {
        var query = new GetConversationQuery(conversationId, beforePosition, limit);
        var conversation = await sender.Send(query, cancellationToken);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    [HttpPatch("conversations/{conversationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Rename(
        Guid conversationId, [FromBody] RenameConversationRequest request, CancellationToken cancellationToken)
    {
        var renamed = await sender.Send(new RenameConversationCommand(conversationId, request.Title.Trim()), cancellationToken);
        return renamed ? NoContent() : NotFound();
    }

    [HttpPut("conversations/{conversationId:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Archive(Guid conversationId, CancellationToken cancellationToken) =>
        SetArchivedAsync(conversationId, true, cancellationToken);

    [HttpDelete("conversations/{conversationId:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Restore(Guid conversationId, CancellationToken cancellationToken) =>
        SetArchivedAsync(conversationId, false, cancellationToken);

    private async Task<IActionResult> SetArchivedAsync(Guid id, bool archived, CancellationToken cancellationToken) =>
        await sender.Send(new SetConversationArchiveCommand(id, archived), cancellationToken)
            ? NoContent() : NotFound();

    [HttpDelete("conversations/{conversationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid conversationId, CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(new DeleteConversationCommand(conversationId), cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
