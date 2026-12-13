using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Dashboards.Commands;
using HrAssistant.Features.Dashboards.DTOs.Requests;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Queries;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.Dashboards.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/dashboards")]
public sealed class DashboardsController(ISender sender) : ControllerBase
{
    [HttpGet("library/{conversationId:guid}")]
    public Task<IReadOnlyList<DashboardSource>> Library(Guid conversationId, CancellationToken cancellationToken) =>
        sender.Send(new GetDashboardLibraryQuery(conversationId), cancellationToken);

    [HttpGet]
    public Task<IReadOnlyList<DashboardSummary>> List([FromQuery] Guid? conversationId, CancellationToken cancellationToken) =>
        sender.Send(new ListDashboardsQuery(conversationId), cancellationToken);

    [HttpGet("{id}")]
    public Task<DashboardResponse> Get(string id, [FromQuery] string? shareToken, CancellationToken cancellationToken) =>
        sender.Send(new GetDashboardQuery(id, shareToken), cancellationToken);

    [HttpPost]
    [ProducesResponseType<DashboardResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DashboardResponse>> Create(
        SaveDashboardRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SaveDashboardCommand(null, request), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id}")]
    public Task<DashboardResponse> Update(string id, SaveDashboardRequest request, CancellationToken cancellationToken) =>
        sender.Send(new SaveDashboardCommand(id, request), cancellationToken);

    [HttpPost("{id}/refresh")]
    public Task<DashboardResponse> Refresh(string id, CancellationToken cancellationToken) =>
        sender.Send(new RefreshDashboardCommand(id), cancellationToken);

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteDashboardCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id}/share")]
    public Task<DashboardShareResponse> Share(string id, CancellationToken cancellationToken) =>
        sender.Send(new ShareDashboardCommand(id), cancellationToken);

    [HttpDelete("{id}/share")]
    public async Task<IActionResult> Revoke(string id, CancellationToken cancellationToken)
    {
        await sender.Send(new RevokeDashboardShareCommand(id), cancellationToken);
        return NoContent();
    }
}
