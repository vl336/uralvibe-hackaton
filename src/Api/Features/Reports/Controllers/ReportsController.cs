using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Features.Reports.Commands;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Queries;
using HrAssistant.Features.IdentityAccess.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.Reports.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ServiceFilter<LocalWorkspace>]
[Route("api/reports")]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
public sealed class ReportsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportResponse>> Create(CreateReportRequest request, CancellationToken cancellationToken)
    {
        var report = await sender.Send(new CreateReportCommand(request.Title, request.ResultId), cancellationToken);
        return report is null ? NotFound() : CreatedAtAction(nameof(Get), new { reportId = report.Id }, report);
    }

    [HttpGet("{reportId}")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportResponse>> Get(string reportId, CancellationToken cancellationToken)
    {
        var report = await sender.Send(new GetReportQuery(reportId), cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpPost("{reportId}/panels")]
    [ProducesResponseType<PanelResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PanelResponse>> AddPanel(
        string reportId, AddPanelRequest request, CancellationToken cancellationToken)
    {
        var command = new AddPanelCommand(reportId, request.ResultId, request.ChartId);
        var panel = await sender.Send(command, cancellationToken);
        return panel is null ? NotFound() : StatusCode(StatusCodes.Status201Created, panel);
    }

    [HttpPost("{reportId}/panels/{panelId}/refresh")]
    [ProducesResponseType<RefreshPanelResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<RefreshPanelResponse>> Refresh(
        string reportId, string panelId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RefreshPanelQuery(reportId, panelId), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }
}
